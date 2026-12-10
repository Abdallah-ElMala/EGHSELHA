using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebCarWash.Application.DTOs.Auth;
using WebCarWash.Application.Interfaces;
using WebCarWash.Application.Interfaces.Repositories;
using WebCarWash.Domain.Entities;
using WebCarWash.Domain.Enums;
using WebCarWash.Infrastructure.Security;

namespace WebCarWash.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;
        private static readonly HttpClient _httpClient = new();

        // Runtime-only fallback store (no hardcoded demo credentials)
        private static readonly ConcurrentDictionary<string, User> _fallbackUsers = new(StringComparer.OrdinalIgnoreCase);

        // Pending registrations held strictly in memory until the 6-digit email OTP is verified
        private sealed class PendingRegistration
        {
            public bool IsTechnician { get; set; }
            public RegisterCustomerDto? CustomerDto { get; set; }
            public RegisterTechnicianDto? TechnicianDto { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string OtpCode { get; set; } = string.Empty;
            public DateTime ExpiryUtc { get; set; }
        }

        private static readonly ConcurrentDictionary<string, PendingRegistration> _pendingRegistrations = new(StringComparer.OrdinalIgnoreCase);

        public AuthService(
            IUnitOfWork unitOfWork,
            IJwtTokenGenerator jwtTokenGenerator,
            IMapper mapper,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<AuthService> logger)
        {
            _unitOfWork = unitOfWork;
            _jwtTokenGenerator = jwtTokenGenerator;
            _mapper = mapper;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        private bool IsDevelopmentEnvironment()
        {
            var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            return string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase);
        }

        private string? ResolveDevCode(bool emailSent, string code)
        {
            // Never expose OTP / reset codes in API responses
            return null;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return new AuthResponseDto { Success = false, Message = "Email address and password are required." };
            }

            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;

            try
            {
                user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to query database for user {Email}. Checking fallback cache.", normalizedEmail);
            }

            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fallback))
            {
                user = fallback;
            }

            if (user == null || !PasswordHasher.Verify(dto.Password, user.PasswordHash))
            {
                return new AuthResponseDto { Success = false, Message = "Invalid email or password. Please check your credentials and try again." };
            }

            // Require Email Confirmation for non-Admin accounts before issuing JWT
            if (!user.IsEmailConfirmed && user.Role != UserRole.ADMIN)
            {
                var otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
                user.EmailConfirmationToken = otpCode;
                user.EmailConfirmationExpiry = DateTime.UtcNow.AddMinutes(2);

                try
                {
                    _unitOfWork.Users.Update(user);
                    await _unitOfWork.CompleteAsync();
                }
                catch
                {
                    _fallbackUsers[normalizedEmail] = user;
                }

                var emailSent = await _emailService.SendEmailAsync(
                    user.Email,
                    "Verify your email address - EGHSELHA",
                    $"<div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                    $"<h2 style='color: #0f172a;'>Hello {user.FullName},</h2>" +
                    $"<p style='color: #475569; font-size: 16px;'>Please verify your email address to complete sign in. Your verification code is:</p>" +
                    $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #a67c37; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                    $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #141416;'>{otpCode}</span>" +
                    $"</div>" +
                    $"<p style='color: #b91c1c; font-weight: bold;'>This code expires in 2 minutes.</p>" +
                    $"</div>");

                return new AuthResponseDto
                {
                    Success = true,
                    RequiresEmailConfirmation = true,
                    Email = user.Email,
                    DevCode = ResolveDevCode(emailSent, otpCode),
                    Message = "Please verify your email address first. A 6-digit verification code has been sent (valid for 2 minutes)."
                };
            }

            // Two-Factor Authentication (2FA) Check
            if (user.TwoFactorEnabled)
            {
                var twoFactorCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
                user.TwoFactorCode = twoFactorCode;
                user.TwoFactorExpiry = DateTime.UtcNow.AddMinutes(10);

                try
                {
                    _unitOfWork.Users.Update(user);
                    await _unitOfWork.CompleteAsync();
                }
                catch
                {
                    _fallbackUsers[normalizedEmail] = user;
                }

                await _emailService.SendEmailAsync(
                    user.Email,
                    "Two-Factor Authentication Code (2FA) - EGHSELHA",
                    $"<div style='font-family: Arial, sans-serif;'>" +
                    $"<h2>Hello {user.FullName},</h2>" +
                    $"<p>Your two-factor authentication code for <strong>EGHSELHA</strong> is:</p>" +
                    $"<h1 style='color: #141416; letter-spacing: 4px;'>{twoFactorCode}</h1>" +
                    $"<p>This code is valid for 10 minutes. If you did not request this, please ignore this email.</p>" +
                    $"</div>");

                return new AuthResponseDto
                {
                    Success = true,
                    RequiresTwoFactor = true,
                    Message = "A two-factor authentication (2FA) code has been sent to your email.",
                    User = _mapper.Map<AuthUserDto>(user)
                };
            }

            // Update LastLogin for Admin
            if (user is Admin admin)
            {
                admin.LastLogin = DateTime.UtcNow;
                try
                {
                    _unitOfWork.Admins.Update(admin);
                    await _unitOfWork.CompleteAsync();
                }
                catch { }
            }

            // Generate Access Token & Refresh Token
            var userDto = _mapper.Map<AuthUserDto>(user);
            var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(userDto);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();
            var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = refreshTokenExpiresAt;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            return new AuthResponseDto
            {
                Success = true,
                Message = "Signed in successfully.",
                Token = token,
                ExpiresAt = expiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = userDto
            };
        }

        public async Task<AuthResponseDto> RegisterCustomerAsync(RegisterCustomerDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            bool emailExists = false;
            try
            {
                emailExists = await _unitOfWork.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            }
            catch
            {
                emailExists = _fallbackUsers.ContainsKey(normalizedEmail);
            }

            if (emailExists)
            {
                return new AuthResponseDto { Success = false, Message = "An account with this email address already exists." };
            }

            // Hold pending registration in memory — do NOT insert into DB until email OTP is verified
            var otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            _pendingRegistrations[normalizedEmail] = new PendingRegistration
            {
                IsTechnician = false,
                CustomerDto = dto,
                FullName = dto.FullName.Trim(),
                Email = normalizedEmail,
                OtpCode = otpCode,
                ExpiryUtc = DateTime.UtcNow.AddMinutes(2)
            };

            // Send Welcome & Confirmation Email with 6-digit code
            var emailSent = await _emailService.SendEmailAsync(
                normalizedEmail,
                "Verify your email address - EGHSELHA",
                $"<div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>Welcome to EGHSELHA, {dto.FullName.Trim()}!</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>Thank you for joining us. Your email verification code is:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #a67c37; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #141416;'>{otpCode}</span>" +
                $"</div>" +
                $"<p style='color: #b91c1c; font-weight: bold;'>This code expires in 2 minutes.</p>" +
                $"</div>");

            return new AuthResponseDto
            {
                Success = true,
                RequiresEmailConfirmation = true,
                Email = normalizedEmail,
                DevCode = ResolveDevCode(emailSent, otpCode),
                Message = "A 6-digit verification code has been sent to your email (valid for 2 minutes)."
            };
        }

        public async Task<AuthResponseDto> RegisterTechnicianAsync(RegisterTechnicianDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            bool emailExists = false;
            try
            {
                emailExists = await _unitOfWork.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            }
            catch
            {
                emailExists = _fallbackUsers.ContainsKey(normalizedEmail);
            }

            if (emailExists)
            {
                return new AuthResponseDto { Success = false, Message = "An account with this email address already exists." };
            }

            // Hold pending registration in memory — do NOT insert into DB until email OTP is verified
            var otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            _pendingRegistrations[normalizedEmail] = new PendingRegistration
            {
                IsTechnician = true,
                TechnicianDto = dto,
                FullName = dto.FullName.Trim(),
                Email = normalizedEmail,
                OtpCode = otpCode,
                ExpiryUtc = DateTime.UtcNow.AddMinutes(2)
            };

            // Send Confirmation Email
            var emailSent = await _emailService.SendEmailAsync(
                normalizedEmail,
                "Verify your email address - EGHSELHA",
                $"<div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>Welcome to the EGHSELHA team, {dto.FullName.Trim()}!</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>Your email verification code is:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #a67c37; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #141416;'>{otpCode}</span>" +
                $"</div>" +
                $"<p style='color: #b91c1c; font-weight: bold;'>This code expires in 2 minutes.</p>" +
                $"</div>");

            return new AuthResponseDto
            {
                Success = true,
                RequiresEmailConfirmation = true,
                Email = normalizedEmail,
                DevCode = ResolveDevCode(emailSent, otpCode),
                Message = "A 6-digit verification code has been sent to your email (valid for 2 minutes)."
            };
        }

        public async Task<AuthUserDto?> GetUserByIdAsync(Guid userId)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user != null) return _mapper.Map<AuthUserDto>(user);
            }
            catch { }

            foreach (var fb in _fallbackUsers.Values)
            {
                if (fb.Id == userId) return _mapper.Map<AuthUserDto>(fb);
            }

            return null;
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto dto)
        {
            ClaimsPrincipal? principal = null;
            try
            {
                principal = _jwtTokenGenerator.GetPrincipalFromExpiredToken(dto.AccessToken);
            }
            catch (Exception ex)
            {
                return new AuthResponseDto { Success = false, Message = $"Invalid access token: {ex.Message}" };
            }

            if (principal == null)
            {
                return new AuthResponseDto { Success = false, Message = "Invalid access token." };
            }

            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? principal.FindFirst("sub")?.Value;

            if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return new AuthResponseDto { Success = false, Message = "Invalid user identity in token." };
            }

            User? user = null;
            try
            {
                user = await _unitOfWork.Users.GetByIdAsync(userId);
            }
            catch { }

            if (user == null)
            {
                foreach (var fb in _fallbackUsers.Values)
                {
                    if (fb.Id == userId) { user = fb; break; }
                }
            }

            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "User not found." };
            }

            if (user.RefreshToken != dto.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                return new AuthResponseDto { Success = false, Message = "Refresh token is invalid or has expired. Please sign in again." };
            }

            // Rotate Refresh Token
            var userDto = _mapper.Map<AuthUserDto>(user);
            var (newToken, newExpiresAt) = _jwtTokenGenerator.GenerateToken(userDto);
            var newRefreshToken = _jwtTokenGenerator.GenerateRefreshToken();
            var newRefreshExpiresAt = DateTime.UtcNow.AddDays(7);

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = newRefreshExpiresAt;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[user.Email.ToLowerInvariant()] = user;
            }

            return new AuthResponseDto
            {
                Success = true,
                Message = "Access token refreshed successfully.",
                Token = newToken,
                ExpiresAt = newExpiresAt,
                RefreshToken = newRefreshToken,
                RefreshTokenExpiresAt = newRefreshExpiresAt,
                User = userDto
            };
        }

        public async Task<bool> RevokeRefreshTokenAsync(string? refreshToken, Guid? userId = null)
        {
            User? user = null;
            if (userId.HasValue)
            {
                try { user = await _unitOfWork.Users.GetByIdAsync(userId.Value); } catch { }
                if (user == null)
                {
                    foreach (var fb in _fallbackUsers.Values)
                    {
                        if (fb.Id == userId.Value) { user = fb; break; }
                    }
                }
            }
            else if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.RefreshToken == refreshToken); } catch { }
                if (user == null)
                {
                    foreach (var fb in _fallbackUsers.Values)
                    {
                        if (fb.RefreshToken == refreshToken) { user = fb; break; }
                    }
                }
            }

            if (user == null) return false;

            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[user.Email.ToLowerInvariant()] = user;
            }

            return true;
        }

        public async Task<AuthResponseDto> VerifyTwoFactorAsync(VerifyTwoFactorDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;

            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "User not found." };
            }

            if (string.IsNullOrWhiteSpace(user.TwoFactorCode) ||
                user.TwoFactorCode != dto.Code ||
                user.TwoFactorExpiry <= DateTime.UtcNow)
            {
                return new AuthResponseDto { Success = false, Message = "Two-factor authentication code is invalid or has expired." };
            }

            // Clear 2FA code once verified
            user.TwoFactorCode = null;
            user.TwoFactorExpiry = null;

            var userDto = _mapper.Map<AuthUserDto>(user);
            var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(userDto);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();
            var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = refreshTokenExpiresAt;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            return new AuthResponseDto
            {
                Success = true,
                Message = "Two-factor authentication verified. Signed in successfully.",
                Token = token,
                ExpiresAt = expiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = userDto
            };
        }

        public async Task<bool> ToggleTwoFactorAsync(Guid userId)
        {
            User? user = null;
            try { user = await _unitOfWork.Users.GetByIdAsync(userId); } catch { }
            if (user == null)
            {
                foreach (var fb in _fallbackUsers.Values)
                {
                    if (fb.Id == userId) { user = fb; break; }
                }
            }

            if (user == null) return false;

            user.TwoFactorEnabled = !user.TwoFactorEnabled;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[user.Email.ToLowerInvariant()] = user;
            }

            return user.TwoFactorEnabled;
        }

        public async Task<bool> SendEmailConfirmationAsync(string email)
        {
            var result = await SendEmailConfirmationDetailedAsync(email);
            return result.Success;
        }

        public async Task<(bool Success, string Message, string? DevCode)> SendEmailConfirmationDetailedAsync(string email)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();

            // Check pending registrations first (not yet in DB)
            if (_pendingRegistrations.TryGetValue(normalizedEmail, out var pending))
            {
                var freshCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
                pending.OtpCode = freshCode;
                pending.ExpiryUtc = DateTime.UtcNow.AddMinutes(2);

                var pendingSent = await _emailService.SendEmailAsync(
                    pending.Email,
                    "New email verification code - EGHSELHA",
                    $"<div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                    $"<h2 style='color: #0f172a;'>Hello {pending.FullName},</h2>" +
                    $"<p style='color: #475569; font-size: 16px;'>Your new verification code is:</p>" +
                    $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #a67c37; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                    $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #141416;'>{freshCode}</span>" +
                    $"</div>" +
                    $"<p style='color: #b91c1c; font-weight: bold;'>This code expires in 2 minutes.</p>" +
                    $"</div>");

                return (true, "A new verification code has been sent to your email (valid for 2 minutes).", ResolveDevCode(pendingSent, freshCode));
            }

            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return (false, "No account found with this email address.", null);
            }

            var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            user.EmailConfirmationToken = code;
            user.EmailConfirmationExpiry = DateTime.UtcNow.AddMinutes(2);

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            var emailSent = await _emailService.SendEmailAsync(
                user.Email,
                "New email verification code - EGHSELHA",
                $"<div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>Hello {user.FullName},</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>Your new verification code is:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #a67c37; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #141416;'>{code}</span>" +
                $"</div>" +
                $"<p style='color: #b91c1c; font-weight: bold;'>This code expires in 2 minutes.</p>" +
                $"</div>");

            return (true, "A new verification code has been sent to your email (valid for 2 minutes).", ResolveDevCode(emailSent, code));
        }

        public async Task<bool> ConfirmEmailAsync(ConfirmEmailDto dto)
        {
            var res = await ConfirmEmailDetailedAsync(dto);
            return res.Success;
        }

        public async Task<AuthResponseDto> ConfirmEmailDetailedAsync(ConfirmEmailDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            // 1. Check pending registrations (not yet persisted to DB until OTP succeeds)
            if (_pendingRegistrations.TryGetValue(normalizedEmail, out var pending))
            {
                if (string.IsNullOrWhiteSpace(pending.OtpCode) || pending.OtpCode.Trim() != dto.Token.Trim())
                {
                    return new AuthResponseDto { Success = false, Message = "Invalid verification code. Please check the code and try again." };
                }

                if (pending.ExpiryUtc < DateTime.UtcNow)
                {
                    return new AuthResponseDto { Success = false, Message = "Verification code has expired (valid for 2 minutes). Please request a new code." };
                }

                // OTP verified -> now create the real verified user in SQL Server
                User createdUser;
                if (pending.IsTechnician && pending.TechnicianDto != null)
                {
                    var technician = _mapper.Map<Technician>(pending.TechnicianDto);
                    technician.Email = normalizedEmail;
                    technician.PasswordHash = PasswordHasher.Hash(pending.TechnicianDto.Password);
                    technician.CreatedAt = DateTime.UtcNow;
                    technician.IsEmailConfirmed = true;
                    technician.IsOnline = true;
                    technician.Rating = 5.0f;
                    technician.AcceptanceRate = 100f;
                    if (string.IsNullOrWhiteSpace(technician.ServiceArea))
                    {
                        technician.ServiceArea = "Cairo";
                    }

                    var zone = await _unitOfWork.ServiceZones.FirstOrDefaultAsync(z => z.Status == ZoneStatus.ACTIVE);
                    technician.ServiceZoneId = zone?.Id;
                    technician.TechnicianApplication = new TechnicianApplication
                    {
                        TechnicianId = technician.Id,
                        HasPressureWasher = true,
                        HasVacuumExtractor = true,
                        HasWaterTankGenerator = true,
                        HasVehicle = true,
                        Status = "Approved"
                    };

                    await _unitOfWork.Technicians.AddAsync(technician);
                    createdUser = technician;
                }
                else if (pending.CustomerDto != null)
                {
                    var customer = _mapper.Map<Customer>(pending.CustomerDto);
                    customer.Email = normalizedEmail;
                    customer.PasswordHash = PasswordHasher.Hash(pending.CustomerDto.Password);
                    customer.CreatedAt = DateTime.UtcNow;
                    customer.IsEmailConfirmed = true;

                    await _unitOfWork.Customers.AddAsync(customer);
                    createdUser = customer;
                }
                else
                {
                    return new AuthResponseDto { Success = false, Message = "Registration session expired. Please register again." };
                }

                var newUserDto = _mapper.Map<AuthUserDto>(createdUser);
                var (newToken, newExpiresAt) = _jwtTokenGenerator.GenerateToken(newUserDto);
                var newRefreshToken = _jwtTokenGenerator.GenerateRefreshToken();
                var newRefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

                createdUser.RefreshToken = newRefreshToken;
                createdUser.RefreshTokenExpiryTime = newRefreshTokenExpiresAt;

                try
                {
                    await _unitOfWork.CompleteAsync();
                    _pendingRegistrations.TryRemove(normalizedEmail, out _);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not save verified user {Email} to database.", normalizedEmail);
                    return new AuthResponseDto { Success = false, Message = "Could not complete registration. Please try again." };
                }

                return new AuthResponseDto
                {
                    Success = true,
                    Message = "Email verified successfully.",
                    Token = newToken,
                    ExpiresAt = newExpiresAt,
                    RefreshToken = newRefreshToken,
                    RefreshTokenExpiresAt = newRefreshTokenExpiresAt,
                    User = newUserDto
                };
            }

            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "User not found." };
            }

            if (string.IsNullOrWhiteSpace(user.EmailConfirmationToken) || user.EmailConfirmationToken.Trim() != dto.Token.Trim())
            {
                return new AuthResponseDto { Success = false, Message = "Invalid verification code. Please check the code and try again." };
            }

            if (user.EmailConfirmationExpiry.HasValue && user.EmailConfirmationExpiry.Value < DateTime.UtcNow)
            {
                return new AuthResponseDto { Success = false, Message = "Verification code has expired (valid for 2 minutes). Please request a new code." };
            }

            user.IsEmailConfirmed = true;
            user.EmailConfirmationToken = null;
            user.EmailConfirmationExpiry = null;

            var userDto = _mapper.Map<AuthUserDto>(user);
            var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(userDto);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();
            var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = refreshTokenExpiresAt;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            return new AuthResponseDto
            {
                Success = true,
                Message = "Email verified successfully.",
                Token = token,
                ExpiresAt = expiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = userDto
            };
        }

        public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            var res = await ForgotPasswordDetailedAsync(dto);
            return res.Success;
        }

        public async Task<(bool Success, string Message, string? DevCode)> ForgotPasswordDetailedAsync(ForgotPasswordDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return (false, "No account found with this email address.", null);
            }

            var resetCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            user.PasswordResetToken = resetCode;
            user.PasswordResetExpiry = DateTime.UtcNow.AddMinutes(15);

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            var emailSent = await _emailService.SendEmailAsync(
                user.Email,
                "Password Reset Code - EGHSELHA",
                $"<div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>Password Reset Request</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>Your password reset verification code is:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #a67c37; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #141416;'>{resetCode}</span>" +
                $"</div>" +
                $"<p style='color: #64748b;'>This code is valid for 15 minutes. If you did not request a password reset, you can safely ignore this email.</p>" +
                $"</div>");

            return (true, "Verification code has been sent to your email.", ResolveDevCode(emailSent, resetCode));
        }

        public async Task<(bool Success, string Message)> VerifyResetCodeAsync(VerifyResetCodeDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return (false, "User not found.");
            }

            if (string.IsNullOrWhiteSpace(user.PasswordResetToken) || user.PasswordResetToken.Trim() != dto.Token.Trim())
            {
                return (false, "Invalid verification code. Please check the code and try again.");
            }

            if (user.PasswordResetExpiry <= DateTime.UtcNow)
            {
                return (false, "Verification code has expired. Please request a new code.");
            }

            return (true, "Code verified successfully. You can now set a new password.");
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null) return false;

            if (string.IsNullOrWhiteSpace(user.PasswordResetToken) ||
                user.PasswordResetToken.Trim() != dto.Token.Trim() ||
                user.PasswordResetExpiry <= DateTime.UtcNow)
            {
                return false;
            }

            user.PasswordHash = PasswordHasher.Hash(dto.NewPassword);
            user.PasswordResetToken = null;
            user.PasswordResetExpiry = null;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            return true;
        }

        public async Task<AuthResponseDto> GoogleLoginAsync(GoogleLoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.IdToken))
            {
                return new AuthResponseDto { Success = false, Message = "Google ID Token is required." };
            }

            string googleSub = string.Empty;
            string googleEmail = string.Empty;
            string googleName = string.Empty;

            // Handle Mock Google Tokens strictly in Development environment
            if (IsDevelopmentEnvironment() && dto.IdToken.StartsWith("mock-google-", StringComparison.OrdinalIgnoreCase))
            {
                googleSub = "google-sub-" + Guid.NewGuid().ToString("N")[..8];
                googleEmail = "google.user@example.com";
                googleName = "Google Verified User";
            }
            else
            {
                // Verify Google token via Google API tokeninfo endpoint
                try
                {
                    var response = await _httpClient.GetAsync($"https://oauth2.googleapis.com/tokeninfo?id_token={dto.IdToken}");
                    if (!response.IsSuccessStatusCode)
                    {
                        return new AuthResponseDto { Success = false, Message = "Google ID Token is invalid or has expired." };
                    }

                    var jsonDoc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                    var root = jsonDoc.RootElement;

                    googleSub = root.TryGetProperty("sub", out var subProp) ? subProp.GetString() ?? "" : "";
                    googleEmail = root.TryGetProperty("email", out var emailProp) ? emailProp.GetString() ?? "" : "";
                    googleName = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() ?? "" : "Google User";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to verify Google token online.");
                    return new AuthResponseDto { Success = false, Message = "Failed to verify Google token with Google servers." };
                }
            }

            if (string.IsNullOrWhiteSpace(googleEmail))
            {
                return new AuthResponseDto { Success = false, Message = "Could not extract email address from Google account." };
            }

            var normalizedEmail = googleEmail.Trim().ToLowerInvariant();
            User? user = null;

            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail || u.GoogleSubjectId == googleSub); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                // Create new Customer account linked to Google
                var newCustomer = new Customer
                {
                    FullName = string.IsNullOrWhiteSpace(googleName) ? "Google User" : googleName,
                    Email = normalizedEmail,
                    Phone = "01000000000",
                    PasswordHash = PasswordHasher.Hash(Guid.NewGuid().ToString("N")),
                    Role = UserRole.CUSTOMER,
                    IsEmailConfirmed = true,
                    GoogleSubjectId = googleSub,
                    CreatedAt = DateTime.UtcNow
                };

                try
                {
                    await _unitOfWork.Customers.AddAsync(newCustomer);
                    await _unitOfWork.CompleteAsync();
                    user = newCustomer;
                }
                catch
                {
                    _fallbackUsers[normalizedEmail] = newCustomer;
                    user = newCustomer;
                }
            }
            else
            {
                user.GoogleSubjectId = googleSub;
                user.IsEmailConfirmed = true;
                try
                {
                    _unitOfWork.Users.Update(user);
                    await _unitOfWork.CompleteAsync();
                }
                catch
                {
                    _fallbackUsers[normalizedEmail] = user;
                }
            }

            var userDto = _mapper.Map<AuthUserDto>(user);
            var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(userDto);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();
            var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = refreshTokenExpiresAt;

            try
            {
                _unitOfWork.Users.Update(user);
                await _unitOfWork.CompleteAsync();
            }
            catch
            {
                _fallbackUsers[normalizedEmail] = user;
            }

            return new AuthResponseDto
            {
                Success = true,
                Message = "Signed in with Google successfully.",
                Token = token,
                ExpiresAt = expiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = userDto
            };
        }
    }
}

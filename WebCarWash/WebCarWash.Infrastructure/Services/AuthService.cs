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
            if (emailSent) return null;
            var exposeWhenUnconfigured = bool.TryParse(_configuration["Auth:ExposeCodeWhenSmtpUnconfigured"], out var v) && v;
            if (IsDevelopmentEnvironment() || exposeWhenUnconfigured)
            {
                return code;
            }
            return null;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return new AuthResponseDto { Success = false, Message = "البريد الإلكتروني وكلمة المرور مطلوبان." };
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

            // Fallback to demo accounts if DB query returned nothing or failed
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fallback))
            {
                user = fallback;
            }

            if (user == null || !PasswordHasher.Verify(dto.Password, user.PasswordHash))
            {
                return new AuthResponseDto { Success = false, Message = "بيانات الدخول غير صحيحة، يرجى التأكد من البريد وكلمة المرور." };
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
                    "رمز تأكيد البريد الإلكتروني - إغسلها",
                    $"<div style='font-family: Arial, sans-serif; direction: rtl; text-align: right; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                    $"<h2 style='color: #0f172a;'>مرحباً {user.FullName}،</h2>" +
                    $"<p style='color: #475569; font-size: 16px;'>يرجى تأكيد بريدك الإلكتروني لإكمال تسجيل الدخول. رمز التحقق الخاص بك هو:</p>" +
                    $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #0d9488; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                    $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #0d9488;'>{otpCode}</span>" +
                    $"</div>" +
                    $"<p style='color: #ef4444; font-weight: bold;'>تنبيه: هذا الرمز صالح لمدة دقيقتين فقط (2 minutes).</p>" +
                    $"</div>");

                return new AuthResponseDto
                {
                    Success = true,
                    RequiresEmailConfirmation = true,
                    Email = user.Email,
                    DevCode = ResolveDevCode(emailSent, otpCode),
                    Message = "يرجى تأكيد بريدك الإلكتروني أولاً. تم إرسال رمز تحقق (6 أرقام) إلى بريدك الإلكتروني، صالح لمدة دقيقتين."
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
                    "رمز التحقق بخطوتين (2FA) - إغسلها",
                    $"<div style='font-family: Arial; direction: rtl; text-align: right;'>" +
                    $"<h2>مرحباً {user.FullName}،</h2>" +
                    $"<p>رمز التحقق بخطوتين الخاص بتسجيل دخولك إلى منصة <strong>إغسلها</strong> هو:</p>" +
                    $"<h1 style='color: #0d9488; letter-spacing: 4px;'>{twoFactorCode}</h1>" +
                    $"<p>صلاحية هذا الرمز 10 دقائق فقط. إذا لم تكن أنت من طلب هذا الرمز، يرجى تجاهل هذه الرسالة.</p>" +
                    $"</div>");

                return new AuthResponseDto
                {
                    Success = true,
                    RequiresTwoFactor = true,
                    Message = "تم إرسال رمز التحقق بخطوتين (2FA) إلى بريدك الإلكتروني.",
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
                Message = "تم تسجيل الدخول بنجاح.",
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
                return new AuthResponseDto { Success = false, Message = "يوجد حساب مسجل بالفعل بهذا البريد الإلكتروني." };
            }

            var customer = _mapper.Map<Customer>(dto);
            customer.Email = normalizedEmail;
            customer.PasswordHash = PasswordHasher.Hash(dto.Password);
            customer.CreatedAt = DateTime.UtcNow;
            customer.IsEmailConfirmed = false;
            
            // 6-digit numeric OTP with 2-minute validity
            var otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            customer.EmailConfirmationToken = otpCode;
            customer.EmailConfirmationExpiry = DateTime.UtcNow.AddMinutes(2);

            try
            {
                await _unitOfWork.Customers.AddAsync(customer);
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not save customer {Email} to database.", normalizedEmail);
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Could not save account to database. Please make sure SQL Server is running and try again."
                };
            }

            // Send Welcome & Confirmation Email with 6-digit code
            var emailSent = await _emailService.SendEmailAsync(
                customer.Email,
                "رمز تأكيد البريد الإلكتروني - إغسلها",
                $"<div style='font-family: Arial, sans-serif; direction: rtl; text-align: right; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>أهلاً بك يا {customer.FullName} في منصة إغسلها!</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>شكراً لانضمامك إلينا. رمز التحقق الخاص بك هو:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #0d9488; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #0d9488;'>{otpCode}</span>" +
                $"</div>" +
                $"<p style='color: #ef4444; font-weight: bold;'>تنبيه: هذا الرمز صالح لمدة دقيقتين فقط (2 minutes).</p>" +
                $"</div>");

            return new AuthResponseDto
            {
                Success = true,
                RequiresEmailConfirmation = true,
                Email = customer.Email,
                DevCode = ResolveDevCode(emailSent, otpCode),
                Message = "تم إنشاء الحساب بنجاح. تم إرسال كود التحقق (6 أرقام) إلى بريدك الإلكتروني، صالح لمدة دقيقتين."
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
                return new AuthResponseDto { Success = false, Message = "يوجد حساب مسجل بالفعل بهذا البريد الإلكتروني." };
            }

            var technician = _mapper.Map<Technician>(dto);
            technician.Email = normalizedEmail;
            technician.PasswordHash = PasswordHasher.Hash(dto.Password);
            technician.CreatedAt = DateTime.UtcNow;
            technician.IsEmailConfirmed = false;
            
            // 6-digit numeric OTP with 2-minute validity
            var otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            technician.EmailConfirmationToken = otpCode;
            technician.EmailConfirmationExpiry = DateTime.UtcNow.AddMinutes(2);
            technician.IsOnline = true;
            technician.Rating = 5.0f;
            technician.AcceptanceRate = 100f;
            if (string.IsNullOrWhiteSpace(technician.ServiceArea))
            {
                technician.ServiceArea = "Cairo";
            }

            try
            {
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
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not save technician {Email} to database.", normalizedEmail);
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Could not save technician account to database. Please make sure SQL Server is running and try again."
                };
            }

            // Send Confirmation Email
            var emailSent = await _emailService.SendEmailAsync(
                technician.Email,
                "رمز تأكيد البريد الإلكتروني - إغسلها",
                $"<div style='font-family: Arial, sans-serif; direction: rtl; text-align: right; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>أهلاً بك يا كابتن {technician.FullName} في فريق إغسلها!</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>رمز التحقق الخاص بك هو:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #0d9488; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #0d9488;'>{otpCode}</span>" +
                $"</div>" +
                $"<p style='color: #ef4444; font-weight: bold;'>تنبيه: هذا الرمز صالح لمدة دقيقتين فقط (2 minutes).</p>" +
                $"</div>");

            return new AuthResponseDto
            {
                Success = true,
                RequiresEmailConfirmation = true,
                Email = technician.Email,
                DevCode = ResolveDevCode(emailSent, otpCode),
                Message = "تم إنشاء الحساب بنجاح. تم إرسال كود التحقق (6 أرقام) إلى بريدك الإلكتروني، صالح لمدة دقيقتين."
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
                return new AuthResponseDto { Success = false, Message = $"رمز الوصول غير صالح: {ex.Message}" };
            }

            if (principal == null)
            {
                return new AuthResponseDto { Success = false, Message = "رمز الوصول غير صالح." };
            }

            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? principal.FindFirst("sub")?.Value;

            if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return new AuthResponseDto { Success = false, Message = "بيانات هوية المستخدم في الرمز غير صالحة." };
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
                return new AuthResponseDto { Success = false, Message = "المستخدم غير موجود." };
            }

            if (user.RefreshToken != dto.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                return new AuthResponseDto { Success = false, Message = "رمز التحديث (Refresh Token) غير صالح أو انتهت صلاحيته. يرجى تسجيل الدخول مجدداً." };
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
                Message = "تم تحديث رمز الوصول بنجاح.",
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
                return new AuthResponseDto { Success = false, Message = "المستخدم غير موجود." };
            }

            if (string.IsNullOrWhiteSpace(user.TwoFactorCode) ||
                user.TwoFactorCode != dto.Code ||
                user.TwoFactorExpiry <= DateTime.UtcNow)
            {
                return new AuthResponseDto { Success = false, Message = "رمز التحقق بخطوتين (2FA) غير صحيح أو انتهت صلاحيته." };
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
                Message = "تم تأكيد التحقق بخطوتين وتسجيل الدخول بنجاح.",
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
            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return (false, "البريد الإلكتروني غير مسجل لدينا.", null);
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
                "رمز تأكيد البريد الإلكتروني الجديد - إغسلها",
                $"<div style='font-family: Arial, sans-serif; direction: rtl; text-align: right; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>مرحباً {user.FullName}،</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>رمز التحقق الجديد الخاص بك هو:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #0d9488; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #0d9488;'>{code}</span>" +
                $"</div>" +
                $"<p style='color: #ef4444; font-weight: bold;'>تنبيه: هذا الرمز صالح لمدة دقيقتين فقط (2 minutes).</p>" +
                $"</div>");

            return (true, "تم إرسال كود تحقق جديد إلى بريدك الإلكتروني (صالح لمدة دقيقتين).", ResolveDevCode(emailSent, code));
        }

        public async Task<bool> ConfirmEmailAsync(ConfirmEmailDto dto)
        {
            var res = await ConfirmEmailDetailedAsync(dto);
            return res.Success;
        }

        public async Task<AuthResponseDto> ConfirmEmailDetailedAsync(ConfirmEmailDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "المستخدم غير موجود." };
            }

            if (string.IsNullOrWhiteSpace(user.EmailConfirmationToken) || user.EmailConfirmationToken.Trim() != dto.Token.Trim())
            {
                return new AuthResponseDto { Success = false, Message = "رمز التحقق غير صحيح. يرجى التأكد من الرمز وإعادة المحاولة." };
            }

            if (user.EmailConfirmationExpiry.HasValue && user.EmailConfirmationExpiry.Value < DateTime.UtcNow)
            {
                return new AuthResponseDto { Success = false, Message = "انتهت صلاحية رمز التحقق (صالح لمدة دقيقتين). يرجى طلب رمز جديد." };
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
                Message = "تم تأكيد البريد الإلكتروني بنجاح.",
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
                return (false, "البريد الإلكتروني غير مسجل لدينا.", null);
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
                "رمز استعادة كلمة المرور - إغسلها",
                $"<div style='font-family: Arial, sans-serif; direction: rtl; text-align: right; padding: 20px; background-color: #f8fafc; border-radius: 12px;'>" +
                $"<h2 style='color: #0f172a;'>طلب استعادة كلمة المرور</h2>" +
                $"<p style='color: #475569; font-size: 16px;'>رمز التحقق الخاص بإعادة تعيين كلمة المرور هو:</p>" +
                $"<div style='margin: 20px 0; padding: 15px; background: #ffffff; border: 2px dashed #0284c7; border-radius: 8px; text-align: center; display: inline-block; min-width: 200px;'>" +
                $"<span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #0284c7;'>{resetCode}</span>" +
                $"</div>" +
                $"<p style='color: #64748b;'>صلاحية هذا الرمز 15 دقيقة فقط. إذا لم تكن أنت من طلب ذلك، يرجى تجاهل هذه الرسالة.</p>" +
                $"</div>");

            return (true, "تم إرسال رمز التحقق إلى بريدك الإلكتروني.", ResolveDevCode(emailSent, resetCode));
        }

        public async Task<(bool Success, string Message)> VerifyResetCodeAsync(VerifyResetCodeDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            User? user = null;
            try { user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail); } catch { }
            if (user == null && _fallbackUsers.TryGetValue(normalizedEmail, out var fb)) user = fb;

            if (user == null)
            {
                return (false, "المستخدم غير موجود.");
            }

            if (string.IsNullOrWhiteSpace(user.PasswordResetToken) || user.PasswordResetToken.Trim() != dto.Token.Trim())
            {
                return (false, "رمز التحقق غير صحيح. يرجى التأكد من الرمز وإعادة المحاولة.");
            }

            if (user.PasswordResetExpiry <= DateTime.UtcNow)
            {
                return (false, "انتهت صلاحية رمز التحقق. يرجى طلب رمز جديد.");
            }

            return (true, "تم التحقق من الرمز بنجاح. يمكنك الآن كتابة كلمة المرور الجديدة.");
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
                return new AuthResponseDto { Success = false, Message = "Google ID Token مطلوب." };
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
                        return new AuthResponseDto { Success = false, Message = "Google ID Token غير صالح أو منتهي الصلاحية." };
                    }

                    var jsonDoc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                    var root = jsonDoc.RootElement;

                    googleSub = root.TryGetProperty("sub", out var subProp) ? subProp.GetString() ?? "" : "";
                    googleEmail = root.TryGetProperty("email", out var emailProp) ? emailProp.GetString() ?? "" : "";
                    googleName = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() ?? "" : "مستخدم جوجل";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to verify Google token online.");
                    return new AuthResponseDto { Success = false, Message = "فشل التحقق من رمز جوجل مع خوادم Google." };
                }
            }

            if (string.IsNullOrWhiteSpace(googleEmail))
            {
                return new AuthResponseDto { Success = false, Message = "تعذر استخراج البريد الإلكتروني من حساب Google." };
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
                    FullName = string.IsNullOrWhiteSpace(googleName) ? "مستخدم جوجل" : googleName,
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
                Message = "تم تسجيل الدخول بحساب Google بنجاح.",
                Token = token,
                ExpiresAt = expiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = userDto
            };
        }
    }
}

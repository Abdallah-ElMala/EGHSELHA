// src/pages/auth/Login.jsx
import React, { useState, useEffect } from 'react';
import { useNavigate, useLocation, Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import EghselhaLogo from '../../component/EghselhaLogo';
import FieldError from '../../component/FieldError';
import { extractApiErrors, EMAIL_REGEX } from '../../utils/validation';
import {
  KeyRound,
  Mail,
  ArrowLeft,
  ArrowRight,
  CheckCircle2,
  AlertCircle,
  ShieldCheck,
  Eye,
  EyeOff,
  X
} from 'lucide-react';

const lightInputStyle = (hasError) => ({
  width: '100%',
  padding: '12px 14px',
  fontSize: '14px',
  borderRadius: '10px',
  border: hasError ? '1px solid var(--semantic-negative)' : '1px solid var(--hairline-light-strong)',
  background: '#ffffff',
  outline: 'none',
  color: 'var(--ink-primary)',
  boxSizing: 'border-box',
  fontFamily: 'var(--font-sans)',
  transition: 'border-color 180ms var(--ease-luxury), box-shadow 180ms var(--ease-luxury)'
});

const fieldLabelStyle = {
  display: 'flex',
  alignItems: 'center',
  gap: '6px',
  fontSize: '12px',
  fontWeight: 500,
  color: 'var(--ink-secondary)',
  marginBottom: '6px'
};

export default function Login() {
  const { login, verifyTwoFactor, confirmEmail, sendEmailConfirmation, forgotPassword, verifyResetCode, resetPassword } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [form, setForm] = useState({ email: '', password: '' });
  const [showPassword, setShowPassword] = useState(false);
  const [errors, setErrors] = useState({});
  const [loading, setLoading] = useState(false);
  const [globalMessage, setGlobalMessage] = useState(null);

  // 2FA Challenge State
  const [twoFactorActive, setTwoFactorActive] = useState(false);
  const [twoFactorCode, setTwoFactorCode] = useState('');
  const [twoFactorEmail, setTwoFactorEmail] = useState('');

  // Unconfirmed Email OTP Challenge State
  const [emailVerifyActive, setEmailVerifyActive] = useState(false);
  const [emailVerifyTarget, setEmailVerifyTarget] = useState('');
  const [emailVerifyCode, setEmailVerifyCode] = useState('');
  const [emailVerifyTimer, setEmailVerifyTimer] = useState(120);

  // Forgot Password Modal State
  const [showForgotModal, setShowForgotModal] = useState(false);
  const [forgotStep, setForgotStep] = useState(1);
  const [forgotEmail, setForgotEmail] = useState('');
  const [resetToken, setResetToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [forgotMessage, setForgotMessage] = useState(null);
  const [forgotResendTimer, setForgotResendTimer] = useState(0);

  // Resend countdown timer (Forgot Password)
  useEffect(() => {
    if (forgotResendTimer <= 0) return;
    const interval = setInterval(() => {
      setForgotResendTimer((prev) => (prev > 0 ? prev - 1 : 0));
    }, 1000);
    return () => clearInterval(interval);
  }, [forgotResendTimer]);

  // 2-minute countdown timer (Email Confirmation)
  useEffect(() => {
    if (!emailVerifyActive || emailVerifyTimer <= 0) return;
    const interval = setInterval(() => {
      setEmailVerifyTimer((prev) => (prev > 0 ? prev - 1 : 0));
    }, 1000);
    return () => clearInterval(interval);
  }, [emailVerifyActive, emailVerifyTimer]);

  const handleInputChange = (field, value) => {
    setForm((prev) => ({ ...prev, [field]: value }));
    if (errors[field]) {
      setErrors((prev) => {
        const next = { ...prev };
        delete next[field];
        return next;
      });
    }
  };

  const validate = () => {
    const errs = {};
    if (!form.email || !form.email.trim()) {
      errs.email = 'Email address is required.';
    } else if (!EMAIL_REGEX.test(form.email.trim())) {
      errs.email = 'Invalid email address format.';
    }

    if (!form.password) {
      errs.password = 'Password is required.';
    } else if (form.password.length < 6) {
      errs.password = 'Password must be at least 6 characters.';
    }

    setErrors(errs);
    return Object.keys(errs).length === 0;
  };

  const redirectAfterLogin = (role) => {
    const from = location.state?.from?.pathname;
    const r = (role || '').toUpperCase();

    if (r === 'ADMIN') {
      navigate(from && from.startsWith('/admin') ? from : '/admin', { replace: true });
      return;
    }
    if (r === 'TECHNICIAN') {
      navigate(from && from.startsWith('/technician') ? from : '/technician', { replace: true });
      return;
    }
    if (r === 'CUSTOMER') {
      navigate(from && from.startsWith('/customer') ? from : '/customer', { replace: true });
      return;
    }
    navigate('/', { replace: true });
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!validate()) return;

    setLoading(true);
    setGlobalMessage(null);

    try {
      const res = await login(form.email.trim(), form.password);

      if (res.requiresEmailConfirmation) {
        setEmailVerifyActive(true);
        setEmailVerifyTarget(res.email || form.email.trim());
        setEmailVerifyCode('');
        setEmailVerifyTimer(120);
        setGlobalMessage({
          type: 'info',
          text: 'Please verify your email first. A 6-digit code has been sent to your email (valid for 2 minutes).'
        });
        setLoading(false);
        return;
      }

      if (res.requiresTwoFactor) {
        setTwoFactorActive(true);
        setTwoFactorEmail(form.email.trim());
        setGlobalMessage({
          type: 'info',
          text: 'A two-factor authentication code (2FA) has been sent to your email.'
        });
        setLoading(false);
        return;
      }

      redirectAfterLogin(res.user?.role);
    } catch (err) {
      const apiErrors = extractApiErrors(err);
      if (Object.keys(apiErrors).length > 0) {
        setErrors(apiErrors);
      }
      setGlobalMessage({
        type: 'error',
        text: err.message || 'Invalid credentials. Please verify your email and password.'
      });
    } finally {
      setLoading(false);
    }
  };

  const handleVerify2FA = async (e) => {
    e.preventDefault();
    if (!twoFactorCode || twoFactorCode.trim().length !== 6) {
      setErrors({ twoFactorCode: 'Please enter the 6-digit verification code.' });
      return;
    }

    setLoading(true);
    try {
      const res = await verifyTwoFactor(twoFactorEmail, twoFactorCode.trim());
      redirectAfterLogin(res.user?.role);
    } catch (err) {
      setErrors({ twoFactorCode: err.message || 'Invalid or expired verification code.' });
    } finally {
      setLoading(false);
    }
  };

  const handleConfirmEmailLogin = async (e) => {
    e.preventDefault();
    if (!emailVerifyCode || emailVerifyCode.trim().length !== 6) {
      setErrors({ emailVerifyCode: 'Please enter the 6-digit verification code.' });
      return;
    }
    setLoading(true);
    setGlobalMessage(null);
    try {
      const res = await confirmEmail(emailVerifyTarget, emailVerifyCode.trim());
      redirectAfterLogin(res.user?.role);
    } catch (err) {
      setErrors({ emailVerifyCode: err.message || 'Invalid or expired verification code.' });
    } finally {
      setLoading(false);
    }
  };

  const handleResendEmailConfirm = async () => {
    if (emailVerifyTimer > 0 || loading) return;
    setLoading(true);
    setGlobalMessage(null);
    try {
      const res = await sendEmailConfirmation(emailVerifyTarget);
      setEmailVerifyTimer(120);
      setGlobalMessage({
        type: 'info',
        text: 'A new 6-digit verification code has been sent to your email (valid for 2 minutes).'
      });
    } catch (err) {
      setGlobalMessage({ type: 'error', text: err.message || 'Failed to resend code.' });
    } finally {
      setLoading(false);
    }
  };

  const handleSendForgotEmail = async (e) => {
    if (e) e.preventDefault();
    if (!forgotEmail || !EMAIL_REGEX.test(forgotEmail.trim())) {
      setForgotMessage({ type: 'error', text: 'Please enter a valid email address.' });
      return;
    }
    setLoading(true);
    setForgotMessage(null);
    try {
      const res = await forgotPassword(forgotEmail.trim());
      setForgotStep(2);
      setForgotResendTimer(45);
      setForgotMessage({
        type: 'success',
        text: 'Verification code has been sent to your email.'
      });
    } catch (err) {
      setForgotMessage({ type: 'error', text: err.message || 'An error occurred while sending the email.' });
    } finally {
      setLoading(false);
    }
  };

  const handleResendForgotCode = async () => {
    if (forgotResendTimer > 0 || loading) return;
    setLoading(true);
    setForgotMessage(null);
    try {
      const res = await forgotPassword(forgotEmail.trim());
      setForgotResendTimer(45);
      setForgotMessage({
        type: 'success',
        text: 'A fresh verification code has been sent to your email.'
      });
    } catch (err) {
      setForgotMessage({ type: 'error', text: err.message || 'Failed to resend code.' });
    } finally {
      setLoading(false);
    }
  };

  const handleVerifyResetCode = async (e) => {
    e.preventDefault();
    if (!resetToken || !resetToken.trim()) {
      setForgotMessage({ type: 'error', text: 'Please enter the verification code.' });
      return;
    }
    setLoading(true);
    setForgotMessage(null);
    try {
      await verifyResetCode(forgotEmail.trim(), resetToken.trim());
      setForgotStep(3);
      setForgotMessage({
        type: 'success',
        text: 'Code verified successfully! You can now choose a new password.'
      });
    } catch (err) {
      setForgotMessage({ type: 'error', text: err.message || 'Invalid or expired verification code.' });
    } finally {
      setLoading(false);
    }
  };

  const handleResetPassword = async (e) => {
    e.preventDefault();
    if (!newPassword || newPassword.length < 6) {
      setForgotMessage({ type: 'error', text: 'Password must be at least 6 characters.' });
      return;
    }
    if (newPassword !== confirmPassword) {
      setForgotMessage({ type: 'error', text: 'Passwords do not match.' });
      return;
    }
    setLoading(true);
    setForgotMessage(null);
    try {
      await resetPassword({
        email: forgotEmail.trim(),
        token: resetToken.trim(),
        newPassword,
        confirmPassword
      });
      setForgotMessage({
        type: 'success',
        text: 'Password reset successful! You can now sign in.'
      });
      setTimeout(() => {
        setShowForgotModal(false);
        setForgotStep(1);
        setResetToken('');
        setNewPassword('');
        setConfirmPassword('');
        setForm((prev) => ({ ...prev, email: forgotEmail, password: '' }));
      }, 1500);
    } catch (err) {
      setForgotMessage({ type: 'error', text: err.message || 'Password reset failed.' });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div
      dir="ltr"
      style={{
        minHeight: '100vh',
        display: 'grid',
        gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))',
        background: 'var(--alabaster)',
        color: 'var(--ink-primary)'
      }}
    >
      {/* LEFT HALF: Full-Bleed Cinematic Editorial Panel */}
      <div
        style={{
          position: 'relative',
          minHeight: '360px',
          background: '#0a0a0c',
          color: 'var(--ivory)',
          padding: '40px 44px',
          display: 'flex',
          flexDirection: 'column',
          justifyContent: 'space-between',
          overflow: 'hidden'
        }}
      >
        <div
          style={{
            position: 'absolute',
            inset: 0,
            backgroundImage: 'url("/wet-luxury-car.jpg")',
            backgroundSize: 'cover',
            backgroundPosition: 'center',
            zIndex: 0
          }}
        />
        <div
          style={{
            position: 'absolute',
            inset: 0,
            background:
              'linear-gradient(180deg, rgba(10,10,12,0.72) 0%, rgba(10,10,12,0.36) 44%, rgba(10,10,12,0.92) 100%)',
            zIndex: 1
          }}
        />

        <div style={{ position: 'relative', zIndex: 2 }}>
          <Link to="/" style={{ textDecoration: 'none', display: 'inline-block' }}>
            <EghselhaLogo size={34} showText={true} />
          </Link>
        </div>

        <div style={{ position: 'relative', zIndex: 2, maxWidth: '480px', marginTop: '48px' }}>
          <p
            className="lx-enter lx-d1"
            style={{
              fontSize: '12px',
              letterSpacing: '0.14em',
              textTransform: 'uppercase',
              color: 'var(--bronze-dark)',
              margin: '0 0 14px 0',
              fontWeight: 500
            }}
          >
            Mobile Automotive Atelier
          </p>
          <h1
            className="lx-enter lx-d2"
            style={{
              fontFamily: 'var(--font-display)',
              fontSize: 'clamp(40px, 4.4vw, 60px)',
              fontWeight: 400,
              lineHeight: 1.02,
              letterSpacing: '-0.02em',
              color: 'var(--ivory)',
              margin: '0 0 18px 0'
            }}
          >
            Welcome back.
            <br />
            <span style={{ fontStyle: 'italic', color: 'rgba(245, 243, 238, 0.8)' }}>
              Your driveway awaits.
            </span>
          </h1>
          <p
            className="lx-enter lx-d3"
            style={{
              fontSize: '14px',
              lineHeight: 1.65,
              color: 'rgba(245, 243, 238, 0.72)',
              margin: '0 0 36px 0',
              maxWidth: '400px'
            }}
          >
            Sign in to manage bookings, follow your assigned technician live on the map, and access your saved vehicles and wallet.
          </p>

          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              paddingTop: '18px',
              borderTop: '1px solid rgba(245, 243, 238, 0.14)',
              fontSize: '12px',
              color: 'rgba(245, 243, 238, 0.56)'
            }}
          >
            <span>© 2026 EGHSELHA</span>
            <span>On-demand mobile detailing</span>
          </div>
        </div>
      </div>

      {/* RIGHT HALF: Warm Alabaster Editorial Form Canvas */}
      <div
        style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          padding: '48px 32px',
          background: 'var(--alabaster)'
        }}
      >
        <div className="lx-enter lx-d1" style={{ width: '100%', maxWidth: '420px' }}>
          <Link
            to="/"
            className="lx-nav-link"
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              gap: '6px',
              color: 'var(--ink-secondary)',
              fontSize: '13px',
              fontWeight: 500,
              marginBottom: '28px'
            }}
          >
            <ArrowLeft size={14} strokeWidth={1.7} />
            <span>Back to home</span>
          </Link>

          <h2
            style={{
              fontFamily: 'var(--font-display)',
              fontSize: '42px',
              fontWeight: 400,
              lineHeight: 1.05,
              letterSpacing: '-0.02em',
              color: 'var(--ink-primary)',
              margin: '0 0 8px 0'
            }}
          >
            Sign in
          </h2>
          <p style={{ fontSize: '14px', color: 'var(--ink-secondary)', margin: '0 0 28px 0' }}>
            Enter your credentials to access your portal.
          </p>

          {/* Global Alert Notification */}
          {globalMessage && (
            <div
              style={{
                padding: '12px 14px',
                borderRadius: '10px',
                marginBottom: '18px',
                fontSize: '13px',
                display: 'flex',
                alignItems: 'flex-start',
                gap: '10px',
                background: globalMessage.type === 'error' ? 'var(--semantic-negative-bg)' : 'var(--bronze-soft)',
                border: `1px solid ${globalMessage.type === 'error' ? 'rgba(185, 28, 28, 0.24)' : 'rgba(166, 124, 55, 0.28)'}`,
                color: globalMessage.type === 'error' ? 'var(--semantic-negative)' : '#7a571e'
              }}
            >
              {globalMessage.type === 'error' ? (
                <AlertCircle size={16} style={{ flexShrink: 0, marginTop: '2px' }} />
              ) : (
                <CheckCircle2 size={16} style={{ flexShrink: 0, marginTop: '2px' }} />
              )}
              <span>{globalMessage.text}</span>
            </div>
          )}

          {/* Email Confirmation Challenge, 2FA Challenge, or Standard Login Form */}
          {emailVerifyActive ? (
            <form onSubmit={handleConfirmEmailLogin} style={{ display: 'grid', gap: '16px' }}>
              <div
                style={{
                  background: '#ffffff',
                  border: '1px solid var(--hairline-light)',
                  borderRadius: '14px',
                  padding: '20px',
                  textAlign: 'center'
                }}
              >
                <ShieldCheck size={28} strokeWidth={1.6} color="var(--bronze)" style={{ margin: '0 auto 10px' }} />
                <div style={{ fontSize: '15px', fontWeight: 600, color: 'var(--ink-primary)', marginBottom: '6px' }}>
                  Verify your email
                </div>
                <p style={{ fontSize: '13px', color: 'var(--ink-secondary)', margin: 0, lineHeight: 1.5 }}>
                  Enter the 6-digit code sent to <strong>{emailVerifyTarget}</strong>.
                </p>
              </div>

              <div>
                <label style={fieldLabelStyle}>Verification code</label>
                <input
                  type="text"
                  maxLength={6}
                  value={emailVerifyCode}
                  onChange={(e) => {
                    setEmailVerifyCode(e.target.value.replace(/\D/g, ''));
                    setErrors({});
                  }}
                  placeholder="123456"
                  dir="ltr"
                  autoFocus
                  style={{
                    ...lightInputStyle(errors.emailVerifyCode),
                    textAlign: 'center',
                    fontSize: '20px',
                    letterSpacing: '8px',
                    fontWeight: 600
                  }}
                />
                <FieldError error={errors.emailVerifyCode} />
              </div>

              <div
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  padding: '10px 14px',
                  background: 'rgba(0, 0, 0, 0.03)',
                  borderRadius: '8px',
                  fontSize: '12px'
                }}
              >
                <span style={{ color: 'var(--ink-secondary)' }}>
                  {emailVerifyTimer > 0 ? 'Code expires in:' : 'Code expired'}
                </span>
                {emailVerifyTimer > 0 ? (
                  <span style={{ color: 'var(--bronze-dark)', fontWeight: 600 }}>
                    {String(Math.floor(emailVerifyTimer / 60)).padStart(2, '0')}:
                    {String(emailVerifyTimer % 60).padStart(2, '0')}
                  </span>
                ) : (
                  <button
                    type="button"
                    onClick={handleResendEmailConfirm}
                    disabled={loading}
                    style={{
                      background: 'none',
                      border: 'none',
                      color: '#2563eb',
                      fontWeight: 600,
                      cursor: 'pointer',
                      padding: 0,
                      textDecoration: 'underline'
                    }}
                  >
                    Resend code now
                  </button>
                )}
              </div>

              <button
                type="submit"
                disabled={loading || emailVerifyCode.length !== 6 || emailVerifyTimer === 0}
                className="lx-btn lx-glass-btn lx-glass-obsidian"
                style={{
                  width: '100%',
                  minHeight: '48px',
                  borderRadius: '999px',
                  fontSize: '14px',
                  fontWeight: 600,
                  opacity: loading || emailVerifyCode.length !== 6 || emailVerifyTimer === 0 ? 0.65 : 1,
                  cursor: loading || emailVerifyCode.length !== 6 || emailVerifyTimer === 0 ? 'not-allowed' : 'pointer'
                }}
              >
                <span>{loading ? 'Verifying…' : 'Verify & sign in'}</span>
              </button>

              <button
                type="button"
                onClick={() => {
                  setEmailVerifyActive(false);
                  setGlobalMessage(null);
                  setErrors({});
                }}
                style={{
                  background: 'none',
                  border: 'none',
                  color: 'var(--ink-secondary)',
                  fontSize: '13px',
                  cursor: 'pointer',
                  padding: '6px'
                }}
              >
                Back to sign in
              </button>
            </form>
          ) : twoFactorActive ? (
            <form onSubmit={handleVerify2FA} style={{ display: 'grid', gap: '18px' }}>
              <div
                style={{
                  background: '#ffffff',
                  border: '1px solid var(--hairline-light)',
                  borderRadius: '14px',
                  padding: '20px',
                  textAlign: 'center'
                }}
              >
                <div
                  style={{
                    width: '42px',
                    height: '42px',
                    borderRadius: '10px',
                    background: 'var(--bronze-soft)',
                    color: 'var(--bronze)',
                    display: 'grid',
                    placeItems: 'center',
                    margin: '0 auto 10px auto'
                  }}
                >
                  <ShieldCheck size={20} strokeWidth={1.7} />
                </div>
                <b style={{ fontSize: '15px', color: 'var(--ink-primary)', display: 'block', fontWeight: 600 }}>
                  Two-factor verification
                </b>
                <small style={{ fontSize: '13px', color: 'var(--ink-secondary)', display: 'block', marginTop: '4px' }}>
                  Enter the 6-digit code sent to <span className="mono-num" style={{ color: 'var(--ink-primary)' }}>{twoFactorEmail}</span>
                </small>
              </div>

              <div>
                <label style={fieldLabelStyle}>Verification code</label>
                <input
                  type="text"
                  maxLength={6}
                  value={twoFactorCode}
                  onChange={(e) => setTwoFactorCode(e.target.value.replace(/\D/g, ''))}
                  placeholder="123456"
                  autoFocus
                  style={{
                    ...lightInputStyle(errors.twoFactorCode),
                    textAlign: 'center',
                    letterSpacing: '8px',
                    fontSize: '20px',
                    fontFamily: 'var(--font-mono)',
                    fontWeight: 600
                  }}
                />
                <FieldError error={errors.twoFactorCode} />
              </div>

              <button
                type="submit"
                disabled={loading}
                className="lx-btn lx-glass-btn lx-glass-obsidian"
                style={{
                  width: '100%',
                  minHeight: '48px',
                  borderRadius: '999px',
                  fontSize: '14px',
                  fontWeight: 600,
                  display: 'inline-flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  gap: '8px',
                  opacity: loading ? 0.6 : 1
                }}
              >
                <span>{loading ? 'Verifying…' : 'Confirm code & sign in'}</span>
                {!loading && <ArrowRight size={15} strokeWidth={1.9} className="lx-arrow" />}
              </button>

              <button
                type="button"
                onClick={() => setTwoFactorActive(false)}
                style={{
                  background: 'none',
                  border: 'none',
                  color: 'var(--ink-secondary)',
                  fontSize: '13px',
                  cursor: 'pointer',
                  textAlign: 'center'
                }}
              >
                Back to sign in
              </button>
            </form>
          ) : (
            <form onSubmit={handleSubmit} style={{ display: 'grid', gap: '18px' }}>
              <div>
                <label style={fieldLabelStyle}>
                  <Mail size={14} strokeWidth={1.6} color="var(--ink-muted)" />
                  Email address
                </label>
                <input
                  type="email"
                  value={form.email}
                  onChange={(e) => handleInputChange('email', e.target.value)}
                  placeholder="name@example.com"
                  dir="ltr"
                  style={lightInputStyle(errors.email)}
                  onFocus={(e) => {
                    if (!errors.email) {
                      e.target.style.borderColor = 'var(--bronze)';
                      e.target.style.boxShadow = '0 0 0 3px rgba(166, 124, 55, 0.12)';
                    }
                  }}
                  onBlur={(e) => {
                    if (!errors.email) {
                      e.target.style.borderColor = 'var(--hairline-light-strong)';
                      e.target.style.boxShadow = 'none';
                    }
                  }}
                />
                <FieldError error={errors.email} />
              </div>

              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '6px' }}>
                  <label style={{ ...fieldLabelStyle, marginBottom: 0 }}>
                    <KeyRound size={14} strokeWidth={1.6} color="var(--ink-muted)" />
                    Password
                  </label>
                  <button
                    type="button"
                    onClick={() => {
                      setShowForgotModal(true);
                      setForgotEmail(form.email);
                    }}
                    style={{
                      background: 'none',
                      border: 'none',
                      color: 'var(--bronze)',
                      fontSize: '12px',
                      fontWeight: 500,
                      cursor: 'pointer',
                      padding: 0
                    }}
                  >
                    Forgot password?
                  </button>
                </div>
                <div style={{ position: 'relative' }}>
                  <input
                    type={showPassword ? 'text' : 'password'}
                    value={form.password}
                    onChange={(e) => handleInputChange('password', e.target.value)}
                    placeholder="••••••••"
                    dir="ltr"
                    style={{ ...lightInputStyle(errors.password), paddingRight: '42px' }}
                    onFocus={(e) => {
                      if (!errors.password) {
                        e.target.style.borderColor = 'var(--bronze)';
                        e.target.style.boxShadow = '0 0 0 3px rgba(166, 124, 55, 0.12)';
                      }
                    }}
                    onBlur={(e) => {
                      if (!errors.password) {
                        e.target.style.borderColor = 'var(--hairline-light-strong)';
                        e.target.style.boxShadow = 'none';
                      }
                    }}
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    aria-label={showPassword ? 'Hide password' : 'Show password'}
                    style={{
                      position: 'absolute',
                      right: '12px',
                      top: '50%',
                      transform: 'translateY(-50%)',
                      background: 'none',
                      border: 'none',
                      padding: '4px',
                      cursor: 'pointer',
                      color: 'var(--ink-muted)',
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center'
                    }}
                  >
                    {showPassword ? <EyeOff size={16} strokeWidth={1.7} /> : <Eye size={16} strokeWidth={1.7} />}
                  </button>
                </div>
                <FieldError error={errors.password} />
              </div>

              <button
                type="submit"
                disabled={loading}
                className="lx-btn lx-glass-btn lx-glass-obsidian"
                style={{
                  width: '100%',
                  minHeight: '48px',
                  borderRadius: '999px',
                  fontSize: '14px',
                  fontWeight: 600,
                  marginTop: '6px',
                  display: 'inline-flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  gap: '8px',
                  opacity: loading ? 0.65 : 1,
                  cursor: loading ? 'not-allowed' : 'pointer'
                }}
              >
                {loading ? (
                  <div
                    style={{
                      width: '16px',
                      height: '16px',
                      border: '2px solid var(--ivory)',
                      borderTopColor: 'transparent',
                      borderRadius: '50%',
                      animation: 'spin 0.8s linear infinite'
                    }}
                  />
                ) : (
                  <>
                    <span>Sign in</span>
                    <ArrowRight size={15} strokeWidth={1.9} className="lx-arrow" />
                  </>
                )}
              </button>
            </form>
          )}

          {/* Footer Register Link */}
          <div
            style={{
              marginTop: '28px',
              paddingTop: '20px',
              borderTop: '1px solid var(--hairline-light)',
              textAlign: 'center',
              fontSize: '14px',
              color: 'var(--ink-secondary)'
            }}
          >
            New to EGHSELHA?{' '}
            <Link
              to="/register"
              className="lx-nav-link"
              style={{
                color: 'var(--ink-primary)',
                fontWeight: 600,
                display: 'inline-flex',
                alignItems: 'center',
                gap: '4px'
              }}
            >
              <span>Create an account</span>
              <ArrowRight size={14} strokeWidth={1.7} />
            </Link>
          </div>
        </div>
      </div>

      {/* Forgot Password Modal */}
      {showForgotModal && (
        <div
          onClick={() => setShowForgotModal(false)}
          style={{
            position: 'fixed',
            inset: 0,
            zIndex: 100,
            background: 'rgba(14, 14, 16, 0.72)',
            backdropFilter: 'blur(10px)',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            padding: '20px'
          }}
        >
          <div
            onClick={(e) => e.stopPropagation()}
            style={{
              width: '100%',
              maxWidth: '440px',
              background: 'var(--alabaster)',
              borderRadius: '16px',
              border: '1px solid var(--hairline-light-strong)',
              overflow: 'hidden',
              boxShadow: '0 24px 60px rgba(0, 0, 0, 0.35)'
            }}
          >
            <div
              style={{
                display: 'flex',
                alignItems: 'flex-start',
                justifyContent: 'space-between',
                gap: '12px',
                padding: '24px 24px 16px',
                borderBottom: '1px solid var(--hairline-light)'
              }}
            >
              <div>
                <h3
                  style={{
                    fontFamily: 'var(--font-display)',
                    fontSize: '28px',
                    fontWeight: 400,
                    margin: '0 0 6px 0',
                    color: 'var(--ink-primary)'
                  }}
                >
                  Reset password
                </h3>
                <p style={{ fontSize: '13px', color: 'var(--ink-secondary)', margin: 0, lineHeight: 1.5 }}>
                  {forgotStep === 1 && 'Enter your registered email and we will send you a verification code.'}
                  {forgotStep === 2 && 'Enter the 6-digit verification code sent to your email.'}
                  {forgotStep === 3 && 'Choose a strong new password for your account.'}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setShowForgotModal(false)}
                aria-label="Close"
                style={{ background: 'none', border: 'none', color: 'var(--ink-muted)', cursor: 'pointer', padding: '4px' }}
              >
                <X size={18} strokeWidth={1.7} />
              </button>
            </div>

            <div style={{ padding: '22px 24px 24px' }}>
              {forgotMessage && (
                <div
                  style={{
                    padding: '10px 14px',
                    borderRadius: '10px',
                    marginBottom: '16px',
                    fontSize: '13px',
                    background: forgotMessage.type === 'error' ? 'var(--semantic-negative-bg)' : 'var(--bronze-soft)',
                    border: `1px solid ${forgotMessage.type === 'error' ? 'rgba(185, 28, 28, 0.24)' : 'rgba(166, 124, 55, 0.28)'}`,
                    color: forgotMessage.type === 'error' ? 'var(--semantic-negative)' : '#7a571e'
                  }}
                >
                  {forgotMessage.text}
                </div>
              )}

              {/* STEP 1: Enter Email */}
              {forgotStep === 1 && (
                <form onSubmit={handleSendForgotEmail} style={{ display: 'grid', gap: '16px' }}>
                  <div>
                    <label style={fieldLabelStyle}>Email address</label>
                    <input
                      type="email"
                      value={forgotEmail}
                      onChange={(e) => setForgotEmail(e.target.value)}
                      placeholder="name@example.com"
                      dir="ltr"
                      required
                      style={lightInputStyle(false)}
                    />
                  </div>
                  <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '10px', marginTop: '6px' }}>
                    <button
                      type="button"
                      className="btn outline"
                      style={{ borderRadius: '999px' }}
                      onClick={() => setShowForgotModal(false)}
                    >
                      Cancel
                    </button>
                    <button
                      type="submit"
                      disabled={loading}
                      className="lx-btn lx-glass-btn lx-glass-obsidian"
                      style={{
                        minHeight: '40px',
                        padding: '0 22px',
                        borderRadius: '999px',
                        fontSize: '13px',
                        fontWeight: 600
                      }}
                    >
                      <span>{loading ? 'Sending…' : 'Send reset code'}</span>
                    </button>
                  </div>
                </form>
              )}

              {/* STEP 2: Enter Verification Code ONLY + Resend Timer */}
              {forgotStep === 2 && (
                <form onSubmit={handleVerifyResetCode} style={{ display: 'grid', gap: '16px' }}>
                  <div>
                    <label style={fieldLabelStyle}>Verification code (6 digits)</label>
                    <input
                      type="text"
                      maxLength={6}
                      value={resetToken}
                      onChange={(e) => setResetToken(e.target.value.replace(/\D/g, ''))}
                      placeholder="123456"
                      dir="ltr"
                      autoFocus
                      required
                      style={{
                        ...lightInputStyle(false),
                        fontSize: '20px',
                        letterSpacing: '6px',
                        textAlign: 'center',
                        fontWeight: '600'
                      }}
                    />
                  </div>

                  {/* Resend Code Countdown / Trigger */}
                  <div
                    style={{
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'space-between',
                      padding: '10px 14px',
                      background: 'rgba(0, 0, 0, 0.03)',
                      borderRadius: '8px',
                      fontSize: '12px'
                    }}
                  >
                    <span style={{ color: 'var(--ink-secondary)' }}>
                      Didn't receive the code?
                    </span>
                    {forgotResendTimer > 0 ? (
                      <span style={{ color: 'var(--bronze-dark)', fontWeight: '600' }}>
                        Resend in {String(Math.floor(forgotResendTimer / 60)).padStart(2, '0')}:
                        {String(forgotResendTimer % 60).padStart(2, '0')}
                      </span>
                    ) : (
                      <button
                        type="button"
                        onClick={handleResendForgotCode}
                        disabled={loading}
                        style={{
                          background: 'none',
                          border: 'none',
                          color: '#2563eb',
                          fontWeight: '600',
                          cursor: 'pointer',
                          padding: 0,
                          textDecoration: 'underline'
                        }}
                      >
                        Resend code now
                      </button>
                    )}
                  </div>

                  <div style={{ display: 'flex', justifyContent: 'space-between', gap: '10px', marginTop: '6px' }}>
                    <button
                      type="button"
                      className="btn outline"
                      style={{ borderRadius: '999px' }}
                      onClick={() => {
                        setForgotStep(1);
                        setForgotMessage(null);
                      }}
                    >
                      Back
                    </button>
                    <button
                      type="submit"
                      disabled={loading || !resetToken}
                      className="lx-btn lx-glass-btn lx-glass-obsidian"
                      style={{
                        minHeight: '40px',
                        padding: '0 22px',
                        borderRadius: '999px',
                        fontSize: '13px',
                        fontWeight: 600
                      }}
                    >
                      <span>{loading ? 'Verifying…' : 'Verify code'}</span>
                    </button>
                  </div>
                </form>
              )}

              {/* STEP 3: Enter New Password ONLY after code verification */}
              {forgotStep === 3 && (
                <form onSubmit={handleResetPassword} style={{ display: 'grid', gap: '14px' }}>
                  <div>
                    <label style={fieldLabelStyle}>New password</label>
                    <input
                      type="password"
                      value={newPassword}
                      onChange={(e) => setNewPassword(e.target.value)}
                      placeholder="••••••••"
                      dir="ltr"
                      autoFocus
                      required
                      style={lightInputStyle(false)}
                    />
                  </div>
                  <div>
                    <label style={fieldLabelStyle}>Confirm password</label>
                    <input
                      type="password"
                      value={confirmPassword}
                      onChange={(e) => setConfirmPassword(e.target.value)}
                      placeholder="••••••••"
                      dir="ltr"
                      required
                      style={lightInputStyle(false)}
                    />
                  </div>
                  <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '10px', marginTop: '8px' }}>
                    <button
                      type="button"
                      className="btn outline"
                      style={{ borderRadius: '999px' }}
                      onClick={() => setShowForgotModal(false)}
                    >
                      Cancel
                    </button>
                    <button
                      type="submit"
                      disabled={loading}
                      className="lx-btn lx-glass-btn lx-glass-obsidian"
                      style={{
                        minHeight: '40px',
                        padding: '0 22px',
                        borderRadius: '999px',
                        fontSize: '13px',
                        fontWeight: 600
                      }}
                    >
                      <span>{loading ? 'Saving…' : 'Save new password'}</span>
                    </button>
                  </div>
                </form>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

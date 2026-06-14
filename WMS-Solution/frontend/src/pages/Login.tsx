import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, apiError } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { useTheme } from '../context/ThemeContext';
import type { AuthTokenResponse, RequestOtpResponse } from '../api/types';

export default function Login() {
  const { login } = useAuth();
  const { theme, toggle } = useTheme();
  const navigate = useNavigate();
  const [step, setStep] = useState<'identifier' | 'otp'>('identifier');
  const [identifier, setIdentifier] = useState('EMP-0001');
  const [challenge, setChallenge] = useState('');
  const [masked, setMasked] = useState('');
  const [devCode, setDevCode] = useState<string | null>(null);
  const [code, setCode] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const requestOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(''); setBusy(true);
    try {
      const { data } = await api.post<RequestOtpResponse>('/auth/request-otp', { identifier });
      setChallenge(data.challenge);
      setMasked(data.maskedDestination);
      setDevCode(data.devCode ?? null);
      if (data.devCode) setCode(data.devCode);
      setStep('otp');
    } catch (err) { setError(apiError(err)); } finally { setBusy(false); }
  };

  const verifyOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(''); setBusy(true);
    try {
      const { data } = await api.post<AuthTokenResponse>('/auth/verify-otp', { challenge, code });
      login(data.accessToken, data.user);
      navigate('/', { replace: true });
    } catch (err) { setError(apiError(err)); } finally { setBusy(false); }
  };

  return (
    <div className="login-wrap">
      <div className="card login-card">
        <div className="row" style={{ justifyContent: 'space-between' }}>
          <h2 style={{ margin: 0 }}>ورود به سامانه</h2>
          <button className="icon-btn" onClick={toggle}>{theme === 'light' ? '🌙' : '☀️'}</button>
        </div>
        <p className="muted">سامانه مدیریت انبار و دارایی</p>

        {step === 'identifier' ? (
          <form onSubmit={requestOtp}>
            <div className="field">
              <label>کد پرسنلی یا شماره موبایل</label>
              <input className="input" value={identifier} onChange={(e) => setIdentifier(e.target.value)} autoFocus />
            </div>
            {error && <p className="error">{error}</p>}
            <button className="btn" style={{ width: '100%' }} disabled={busy}>
              {busy ? '...' : 'دریافت رمز یک‌بارمصرف'}
            </button>
          </form>
        ) : (
          <form onSubmit={verifyOtp}>
            <p className="muted">رمز ارسال‌شده به <b>{masked}</b> را وارد کنید.</p>
            {devCode && <p className="badge amber">کد تست: {devCode}</p>}
            <div className="field">
              <label>رمز یک‌بارمصرف</label>
              <input className="input" value={code} onChange={(e) => setCode(e.target.value)}
                     inputMode="numeric" maxLength={8} autoFocus style={{ letterSpacing: 4, textAlign: 'center' }} />
            </div>
            {error && <p className="error">{error}</p>}
            <button className="btn" style={{ width: '100%' }} disabled={busy}>
              {busy ? '...' : 'ورود'}
            </button>
            <button type="button" className="btn secondary sm" style={{ width: '100%', marginTop: 8 }}
                    onClick={() => { setStep('identifier'); setError(''); }}>
              بازگشت
            </button>
          </form>
        )}
      </div>
    </div>
  );
}

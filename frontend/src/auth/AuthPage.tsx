import { useState } from 'react';
import type { FormEvent } from 'react';
import { FIELD_LIMITS } from '../shared/types';
import { useAuth } from './AuthContext';

export function AuthPage() {
  const { login, register } = useAuth();
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);

    const trimmedEmail = email.trim();
    if (!trimmedEmail) {
      setError('Email is required.');
      return;
    }

    if (mode === 'register' && password.length < FIELD_LIMITS.passwordMin) {
      setError(`Password must be at least ${FIELD_LIMITS.passwordMin} characters.`);
      return;
    }

    if (!password) {
      setError('Password is required.');
      return;
    }

    setSubmitting(true);
    try {
      if (mode === 'login') {
        await login(trimmedEmail, password);
      } else {
        await register(trimmedEmail, password);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Authentication failed.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className="auth-container">
      <div className="card auth-card">
        <h1>ReLoop</h1>
        <p className="subtitle">
          {mode === 'login' ? 'Log in to review your problems.' : 'Create an account to start tracking problems.'}
        </p>

        <form onSubmit={handleSubmit} className="stack">
          <label className="field">
            <span>Email</span>
            <input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              autoComplete="email"
              required
            />
          </label>

          <label className="field">
            <span>Password</span>
            <input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
              minLength={mode === 'register' ? FIELD_LIMITS.passwordMin : undefined}
              required
            />
          </label>

          {error && <p className="error-text" role="alert">{error}</p>}

          <button type="submit" className="btn primary" disabled={submitting}>
            {submitting ? 'Please wait...' : mode === 'login' ? 'Log In' : 'Register'}
          </button>
        </form>

        <div className="auth-switch">
          {mode === 'login' ? (
            <button
              type="button"
              className="btn-link"
              onClick={() => {
                setMode('register');
                setError(null);
              }}
            >
              Need an account? Register
            </button>
          ) : (
            <button
              type="button"
              className="btn-link"
              onClick={() => {
                setMode('login');
                setError(null);
              }}
            >
              Already have an account? Log In
            </button>
          )}
        </div>
      </div>
    </main>
  );
}

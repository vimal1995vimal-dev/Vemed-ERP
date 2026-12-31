import React, { useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import './style.css';

const apiBase = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '');

async function getCsrfToken() {
  const response = await fetch(`${apiBase}/api/auth/csrf-token`, { credentials: 'include' });
  if (!response.ok) throw new Error('Could not initialize secure session.');
  return (await response.json()).requestToken;
}

function Login({ onLogin }) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event) {
    event.preventDefault(); setBusy(true); setError('');
    try {
      const token = await getCsrfToken();
      const response = await fetch(`${apiBase}/api/auth/login`, {
        method: 'POST', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
        body: JSON.stringify({ email, password, rememberMe: false })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Login failed.');
      const authenticatedToken = await getCsrfToken();
      onLogin(data, authenticatedToken);
    } catch (e) { setError(e.message || 'Unable to connect to Vemed ERP API.'); }
    finally { setBusy(false); }
  }

  return <section className="import-panel auth-panel">
    <p className="eyebrow">SECURE ACCESS</p><h2>Sign in to Vemed ERP</h2>
    <form onSubmit={submit}>
      <label htmlFor="login-email">Email</label>
      <input id="login-email" type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} />
      <label htmlFor="login-password">Password</label>
      <input id="login-password" type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
      <button type="submit" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
  </section>;
}

function EmployeeImport({ csrfToken }) {
  const [file, setFile] = useState(null);
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');

  async function upload(event) {
    event.preventDefault();
    if (!file) return;
    setBusy(true); setResult(null); setError('');
    const body = new FormData(); body.append('file', file);
    try {
      const response = await fetch(`${apiBase}/api/employees/import/xlsx`, {
        method: 'POST', body, credentials: 'include', headers: { 'X-CSRF-TOKEN': csrfToken }
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || (response.status === 401 || response.status === 403
        ? 'HR/Admin access is required.' : 'Import failed. Check the file and API logs.'));
      setResult(data);
    } catch (e) { setError(e.message || 'Unable to connect to Vemed ERP API.'); }
    finally { setBusy(false); }
  }

  return <section className="import-panel">
    <div><p className="eyebrow">EMPLOYEE MASTER</p><h2>Import employee register</h2>
      <p>Upload an Excel register to create or update employee records. Only HR/Admin can import.</p>
      <small>Required: E.CODE and NAME. Optional: DATE OF JOINIG, DEPARTMENT, DESIGNATION, EMPLOYMENT TYPE, PHONE, EMAIL and STATUS. XLSX only, max 5 MB.</small>
    </div>
    <form onSubmit={upload}>
      <label htmlFor="employee-file">Excel workbook (.xlsx)</label>
      <input id="employee-file" type="file" accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        onChange={e => { setFile(e.target.files?.[0] || null); setResult(null); setError(''); }} />
      <button type="submit" disabled={!file || busy}>{busy ? 'Importing…' : 'Import employee details'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
    {result && <div className="message success" role="status"><strong>Import processed</strong>
      <p>Created: {result.created} · Updated: {result.updated} · Skipped: {result.skipped}</p>
      {result.errors?.length > 0 && <ul>{result.errors.map((item, index) => <li key={index}>{item}</li>)}</ul>}
    </div>}
  </section>;
}

function App() {
  const [session, setSession] = useState(null);
  const [csrfToken, setCsrfToken] = useState('');
  const [checking, setChecking] = useState(true);
  const [sessionError, setSessionError] = useState('');

  useEffect(() => {
    let alive = true;
    (async () => {
      try {
        const token = await getCsrfToken();
        const response = await fetch(`${apiBase}/api/auth/me`, { credentials: 'include' });
        if (response.ok && alive) { setSession(await response.json()); setCsrfToken(token); }
      } catch (e) { if (alive) setSessionError(e.message); }
      finally { if (alive) setChecking(false); }
    })();
    return () => { alive = false; };
  }, []);

  async function logout() {
    const response = await fetch(`${apiBase}/api/auth/logout`, {
      method: 'POST', credentials: 'include', headers: { 'X-CSRF-TOKEN': csrfToken }
    });
    if (response.ok) { setSession(null); setCsrfToken(''); }
    else setSessionError('Logout failed. Please retry.');
  }

  if (checking) return <main className="shell"><header><div className="brand">VEMED <span>ERP</span></div></header><p>Checking secure session…</p></main>;

  return <main className="shell">
    <header><div className="brand">VEMED <span>ERP</span></div><div className="subtitle">Human Resources · Attendance · Payroll</div></header>
    {session ? <>
      <section className="hero"><p className="eyebrow">SECURE ERP SESSION</p><h1>Welcome, {session.user?.email}</h1>
        <p>Role: {(session.roles || []).join(', ') || 'No role assigned'}</p>
        <button type="button" onClick={logout}>Sign out</button>
      </section>
      {session.roles?.some(role => role === 'HR' || role === 'Admin') && <EmployeeImport csrfToken={csrfToken} />}
      <section className="modules">{[['01','Employee Master','Employee records and self-service'],['02','Attendance','Manual and biometric attendance'],['03','Leave Management','Employee → Manager → HR'],['04','Monthly Payroll','HR review → Management approval'],['05','Reports','Dashboards and payroll reports'],['06','eSSL Integration','Device integration pending exact model and SDK']].map(([n,title,desc]) =>
        <article key={n}><small>{n}</small><h2>{title}</h2><p>{desc}</p></article>)}</section>
    </> : <><Login onLogin={(data, token) => { setSession(data); setCsrfToken(token); setSessionError(''); }} />
      {sessionError && <p className="message error" role="alert">{sessionError}</p>}</>}
    <footer>Vemed ERP · Secure development foundation · Not production ready</footer>
  </main>;
}

createRoot(document.getElementById('root')).render(<App />);

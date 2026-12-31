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


function AdminUsers({ csrfToken }) {
  const [items, setItems] = useState([]);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState('Employee');
  const [employeeCode, setEmployeeCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  async function load() {
    const response = await fetch(`${apiBase}/api/admin/users`, { credentials: 'include' });
    if (!response.ok) throw new Error('Could not load users. Admin access is required.');
    setItems(await response.json());
  }
  useEffect(() => { load().catch(e => setError(e.message)); }, []);

  async function create(event) {
    event.preventDefault(); setBusy(true); setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/admin/users`, {
        method: 'POST', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ email, password, role, employeeCode: role === 'Employee' ? employeeCode : null })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || data.errors?.join(', ') || 'User creation failed.');
      setMessage('User account created. Share the temporary password securely.');
      setEmail(''); setPassword(''); setEmployeeCode('');
      await load();
    } catch (e) { setError(e.message); }
    finally { setBusy(false); }
  }

  async function setUserStatus(user, isActive) {
    setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/admin/users/${user.id}/status`, {
        method: 'PUT', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ isActive })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Status update failed.');
      await load(); setMessage(`Account ${isActive ? 'activated' : 'deactivated'}.`);
    } catch (e) { setError(e.message); }
  }

  async function changeRole(user, nextRole) {
    setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/admin/users/${user.id}/role`, {
        method: 'PUT', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ role: nextRole })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Role update failed.');
      await load(); setMessage('User role updated.');
    } catch (e) { setError(e.message); }
  }

  return <section className="import-panel">
    <p className="eyebrow">ADMINISTRATION</p><h2>User management</h2>
    <form onSubmit={create}>
      <label htmlFor="new-user-email">Email</label>
      <input id="new-user-email" type="email" required value={email} onChange={e => setEmail(e.target.value)} />
      <label htmlFor="new-user-password">Temporary password</label>
      <input id="new-user-password" type="password" minLength="12" required value={password} onChange={e => setPassword(e.target.value)} />
      <label htmlFor="new-user-role">Role</label>
      <select id="new-user-role" value={role} onChange={e => setRole(e.target.value)}>
        <option>Employee</option><option>HR</option><option>Management</option><option>Admin</option>
      </select>
      {role === 'Employee' && <><label htmlFor="new-user-code">Employee Code</label>
        <input id="new-user-code" required value={employeeCode} onChange={e => setEmployeeCode(e.target.value)} /></>}
      <button type="submit" disabled={busy}>{busy ? 'Creating…' : 'Create account'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
    <h3>Existing accounts</h3>
    <div className="user-list">{items.map(user => <article key={user.id}>
      <strong>{user.email}</strong><p>{(user.roles || []).join(', ')} · {user.employee?.employeeCode || 'No employee link'} · {user.isLocked ? 'Inactive' : 'Active'}</p>
      <label>Change role</label>
      <select value={user.roles?.[0] || 'Employee'} onChange={e => changeRole(user, e.target.value)}>
        <option>Employee</option><option>HR</option><option>Management</option><option>Admin</option>
      </select>
      <button type="button" onClick={() => setUserStatus(user, user.isLocked)}> {user.isLocked ? 'Activate' : 'Deactivate'} </button>
    </article>)}</div>
  </section>;
}


function EmployeeSelfService({ csrfToken }) {
  const [profile, setProfile] = useState(null);
  const [phone, setPhone] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  useEffect(() => {
    let alive = true;
    fetch(`${apiBase}/api/self-service/profile`, { credentials: 'include' })
      .then(async response => {
        const data = await response.json().catch(() => ({}));
        if (!response.ok) throw new Error(data.message || 'Could not load your employee profile.');
        if (alive) { setProfile(data); setPhone(data.phone || ''); }
      })
      .catch(e => { if (alive) setError(e.message); });
    return () => { alive = false; };
  }, []);

  async function save(event) {
    event.preventDefault(); setBusy(true); setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/self-service/profile/contact`, {
        method: 'PUT', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ phone })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Could not save contact details.');
      setMessage(data.message || 'Contact details updated.');
      setProfile(current => current ? { ...current, phone: data.phone } : current);
    } catch (e) { setError(e.message); }
    finally { setBusy(false); }
  }

  return <section className="import-panel">
    <div><p className="eyebrow">EMPLOYEE SELF-SERVICE</p><h2>My employee profile</h2>
      {profile ? <><p><strong>{profile.fullName}</strong> · {profile.employeeCode}</p>
        <p>{profile.department || 'Department not set'} · {profile.designation || 'Designation not set'}</p>
        <p>Employment: {profile.employmentType || 'Not specified'} · Joined: {profile.joiningDate || 'Not specified'}</p>
        <p>Email: {profile.email || 'Not specified'}</p></> : <p>Your profile information will appear here once HR links your account to Employee Master.</p>}
    </div>
    <form onSubmit={save}>
      <label htmlFor="self-phone">Contact phone</label>
      <input id="self-phone" type="tel" maxLength="30" value={phone} onChange={e => setPhone(e.target.value)} disabled={!profile} />
      <button type="submit" disabled={!profile || busy}>{busy ? 'Saving…' : 'Update contact details'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
    <small>Only your own linked Employee Master profile is accessible. Bank and identity documents are not collected in this screen.</small>
  </section>;
}


function EmployeeLeave({ csrfToken }) {
  const [leaveType, setLeaveType] = useState('Annual');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [reason, setReason] = useState('');
  const [items, setItems] = useState([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  async function load() {
    const response = await fetch(`${apiBase}/api/leave/mine`, { credentials: 'include' });
    const data = await response.json().catch(() => []);
    if (!response.ok) throw new Error(data.message || 'Could not load leave requests.');
    setItems(data);
  }
  useEffect(() => { load().catch(e => setError(e.message)); }, []);

  async function apply(event) {
    event.preventDefault(); setBusy(true); setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/leave`, {
        method: 'POST', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ leaveType, startDate, endDate, reason })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Leave application failed.');
      setMessage('Leave request submitted for review.');
      setStartDate(''); setEndDate(''); setReason('');
      await load();
    } catch (e) { setError(e.message); }
    finally { setBusy(false); }
  }

  return <section className="import-panel">
    <div><p className="eyebrow">LEAVE MANAGEMENT</p><h2>Apply for leave</h2>
      <p>Submit a leave request and track its review status.</p>
    </div>
    <form onSubmit={apply}>
      <label htmlFor="leave-type">Leave type</label>
      <select id="leave-type" value={leaveType} onChange={e => setLeaveType(e.target.value)}>
        <option>Annual</option><option>Sick</option><option>Unpaid</option><option>Other</option>
      </select>
      <label htmlFor="leave-start">Start date</label>
      <input id="leave-start" type="date" required value={startDate} onChange={e => setStartDate(e.target.value)} />
      <label htmlFor="leave-end">End date</label>
      <input id="leave-end" type="date" required min={startDate || undefined} value={endDate} onChange={e => setEndDate(e.target.value)} />
      <label htmlFor="leave-reason">Reason</label>
      <textarea id="leave-reason" required maxLength="1000" value={reason} onChange={e => setReason(e.target.value)} />
      <button type="submit" disabled={busy || !startDate || !endDate}>{busy ? 'Submitting…' : 'Submit leave request'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
    <div className="leave-list"><h3>My leave requests</h3>{items.map(item => <article key={item.id}>
      <strong>{item.leaveType} · {item.status}</strong>
      <p>{item.startDate} to {item.endDate}</p><p>{item.reason}</p>
      {item.reviewerComment && <small>Reviewer: {item.reviewerComment}</small>}
    </article>)}</div>
  </section>;
}

function LeaveApprovals({ csrfToken }) {
  const [items, setItems] = useState([]);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [busyId, setBusyId] = useState(null);
  async function load() {
    const response = await fetch(`${apiBase}/api/leave`, { credentials: 'include' });
    if (!response.ok) throw new Error('Could not load leave approvals.');
    setItems(await response.json());
  }
  useEffect(() => { load().catch(e => setError(e.message)); }, []);

  async function decide(item, decision) {
    setBusyId(item.id); setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/leave/${item.id}/decision`, {
        method: 'PUT', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ decision, comment: null })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Could not update leave request.');
      await load(); setMessage(`Leave request ${decision.toLowerCase()}.`);
    } catch (e) { setError(e.message); }
    finally { setBusyId(null); }
  }
  return <section className="import-panel leave-list">
    <div><p className="eyebrow">HR / MANAGEMENT</p><h2>Leave approvals</h2><p>Review employee leave requests.</p></div>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
    {items.map(item => <article key={item.id}>
      <strong>{item.employeeName} ({item.employeeCode}) · {item.leaveType}</strong>
      <p>{item.startDate} to {item.endDate} · {item.status}</p><p>{item.reason}</p>
      {item.status === 'Pending' && <div className="leave-actions">
        <button type="button" disabled={busyId === item.id} onClick={() => decide(item, 'Approved')}>Approve</button>
        <button type="button" disabled={busyId === item.id} onClick={() => decide(item, 'Rejected')}>Reject</button>
      </div>}
      {item.reviewerComment && <small>{item.reviewerComment}</small>}
    </article>)}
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
      {session.roles?.includes('Admin') && <AdminUsers csrfToken={csrfToken} />}
      {session.roles?.includes('Employee') && <EmployeeLeave csrfToken={csrfToken} />}
      {session.roles?.some(role => ['HR', 'Management', 'Admin'].includes(role)) && <LeaveApprovals csrfToken={csrfToken} />}
      {session.roles?.includes('Employee') && <EmployeeSelfService csrfToken={csrfToken} />}
      <section className="modules">{[['01','Employee Master','Employee records and self-service'],['02','Attendance','Manual and biometric attendance'],['03','Leave Management','Employee → Manager → HR'],['04','Monthly Payroll','HR review → Management approval'],['05','Reports','Dashboards and payroll reports'],['06','eSSL Integration','Device integration pending exact model and SDK']].map(([n,title,desc]) =>
        <article key={n}><small>{n}</small><h2>{title}</h2><p>{desc}</p></article>)}</section>
    </> : <><Login onLogin={(data, token) => { setSession(data); setCsrfToken(token); setSessionError(''); }} />
      {sessionError && <p className="message error" role="alert">{sessionError}</p>}</>}
    <footer>Vemed ERP · Secure development foundation · Not production ready</footer>
  </main>;
}

createRoot(document.getElementById('root')).render(<App />);

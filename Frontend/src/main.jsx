import React, { useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import './style.css';

if ('serviceWorker' in navigator && import.meta.env.PROD) {
  window.addEventListener('load', () => navigator.serviceWorker.register('/sw.js').catch(() => {}));
}

const apiBase = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '');

async function getCsrfToken() {
  const response = await fetch(`${apiBase}/api/auth/csrf-token`, { credentials: 'include' });
  if (!response.ok) throw new Error('Could not initialize secure session.');
  return (await response.json()).requestToken;
}

function Login({ onLogin }) {
  const [email, setEmail] = useState('');
  const [loginId, setLoginId] = useState('');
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
    <div className="auth-brand"><img src="/vemed-logo.svg" alt="Vemed Pharmaceuticals" /></div>
    <p className="eyebrow">VEMED PHARMACEUTICALS · SECURE ACCESS</p><h2>Company ERP Sign in</h2>
    <p>API &amp; intermediates manufacturing · Quality-focused operations · People, attendance and payroll management.</p>
    <form onSubmit={submit}>
      <label htmlFor="login-email">Email or Login User ID</label>
      <input id="login-email" type="text" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} />
      <label htmlFor="login-password">Password</label>
      <input id="login-password" type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
      <button type="submit" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
  </section>;
}

function FirstAdminSetup() {
  const [token, setToken] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  async function submit(event) {
    event.preventDefault(); setError(''); setMessage('');
    if (password !== confirm) { setError('Passwords do not match.'); return; }
    setBusy(true);
    try {
      const csrf = await getCsrfToken();
      const response = await fetch(apiBase + '/api/auth/bootstrap-admin', {
        method: 'POST', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf },
        body: JSON.stringify({ token, email: 'production@vemedpharmaceuticals.com', password })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || data.errors?.join(', ') || 'Admin setup failed.');
      setMessage(data.message || 'Initial Admin account created. You can now sign in.');
      setToken(''); setPassword(''); setConfirm('');
    } catch (e) { setError(e.message || 'Admin setup failed.'); }
    finally { setBusy(false); }
  }
  return <section className="import-panel auth-panel">
    <div className="auth-brand"><img src="/vemed-logo.svg" alt="Vemed Pharmaceuticals" /></div>
    <p className="eyebrow">ONE-TIME INITIALIZATION</p><h2>Create first Super Admin</h2>
    <p>Only works while the account database is empty and the one-time server token is configured.</p>
    <form onSubmit={submit}>
      <label>Admin email</label><input type="email" value="production@vemedpharmaceuticals.com" readOnly />
      <label htmlFor="bootstrap-token">One-time setup token</label>
      <input id="bootstrap-token" type="password" autoComplete="off" required value={token} onChange={e => setToken(e.target.value)} />
      <label htmlFor="bootstrap-password">Create password (12+ characters)</label>
      <input id="bootstrap-password" type="password" autoComplete="new-password" minLength="12" required value={password} onChange={e => setPassword(e.target.value)} />
      <label htmlFor="bootstrap-confirm">Confirm password</label>
      <input id="bootstrap-confirm" type="password" autoComplete="new-password" minLength="12" required value={confirm} onChange={e => setConfirm(e.target.value)} />
      <button type="submit" disabled={busy}>{busy ? 'Creating Admin…' : 'Create Super Admin'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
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


function ReportingManagerAssignment({ csrfToken }) {
  const [employees,setEmployees]=useState([]);
  const [employeeId,setEmployeeId]=useState('');
  const [managerId,setManagerId]=useState('');
  const [busy,setBusy]=useState(false);
  const [loading,setLoading]=useState(true);
  const [error,setError]=useState('');
  const [message,setMessage]=useState('');

  async function load() {
    setLoading(true);setError('');
    try {
      const firstResponse=await fetch(`${apiBase}/api/employees?page=1&pageSize=200`,{credentials:'include'});
      const firstData=await firstResponse.json().catch(()=>({}));
      if(!firstResponse.ok)throw new Error(firstData.message||'Could not load employees.');
      const list=[...(firstData.items||[])];
      const total=Number(firstData.total||list.length);
      const pages=Math.ceil(total/200);
      for(let page=2;page<=pages;page++){
        const response=await fetch(`${apiBase}/api/employees?page=${page}&pageSize=200`,{credentials:'include'});
        const data=await response.json().catch(()=>({}));
        if(!response.ok)throw new Error(data.message||'Could not load all employee records.');
        list.push(...(data.items||[]));
      }
      setEmployees(list);
      if(list.length&&!employeeId) {
        const first=list[0];setEmployeeId(String(first.id));
        setManagerId(first.reportingManagerEmployeeId?String(first.reportingManagerEmployeeId):'');
      }
    } catch(e){setError(e.message||'Could not load employees.');}
    finally{setLoading(false);}
  }
  useEffect(()=>{load();},[]);
  function chooseEmployee(value) {
    setEmployeeId(value);
    const selected=employees.find(x=>String(x.id)===value);
    setManagerId(selected?.reportingManagerEmployeeId?String(selected.reportingManagerEmployeeId):'');
    setMessage('');setError('');
  }
  async function save(event) {
    event.preventDefault();setBusy(true);setError('');setMessage('');
    try {
      const response=await fetch(`${apiBase}/api/employees/${employeeId}/reporting-manager`,{
        method:'PUT',credentials:'include',
        headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrfToken},
        body:JSON.stringify({reportingManagerEmployeeId:managerId?Number(managerId):null})
      });
      const data=await response.json().catch(()=>({}));
      if(!response.ok)throw new Error(data.message||'Could not save reporting manager.');
      setEmployees(items=>items.map(x=>x.id===Number(employeeId)?{...x,reportingManagerEmployeeId:data.reportingManagerEmployeeId}:x));
      setMessage('Reporting Manager assignment saved.');
    } catch(e){setError(e.message||'Save failed.');}
    finally{setBusy(false);}
  }
  const choices=employees.filter(x=>x.isActive&&String(x.id)!==employeeId);
  return <section className="import-panel">
    <p className="eyebrow">REPORTING STRUCTURE</p><h2>Assign Reporting Manager</h2>
    <p>Select an employee and assign an active manager. Choose “No manager” to route leave requests directly to HR.</p>
    {loading?<p>Loading employees…</p>:employees.length===0?<p>No employee records found. Import the employee register first.</p>:
      <form onSubmit={save}>
        <label htmlFor="reporting-employee">Employee</label>
        <select id="reporting-employee" value={employeeId} onChange={e=>chooseEmployee(e.target.value)} required>
          {employees.map(x=><option key={x.id} value={x.id}>{x.employeeCode} — {x.fullName}</option>)}
        </select>
        <label htmlFor="reporting-manager">Reporting Manager</label>
        <select id="reporting-manager" value={managerId} onChange={e=>{setManagerId(e.target.value);setMessage('');}}>
          <option value="">No manager — send leave directly to HR</option>
          {choices.map(x=><option key={x.id} value={x.id}>{x.employeeCode} — {x.fullName}</option>)}
        </select>
        <button type="submit" disabled={busy||!employeeId}>{busy?'Saving…':'Save Reporting Manager'}</button>
      </form>}
    {error&&<p className="message error" role="alert">{error}</p>}
    {message&&<p className="message success" role="status">{message}</p>}
  </section>;
}


function AdminUsers({ csrfToken }) {
  const [items, setItems] = useState([]);
  const [email, setEmail] = useState('');
  const [loginId, setLoginId] = useState('');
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
        body: JSON.stringify({ email, loginId, password, role, employeeCode: role === 'Employee' ? employeeCode : null })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || data.errors?.join(', ') || 'User creation failed.');
      setMessage('User account created. Share the temporary password securely.');
      setEmail(''); setLoginId(''); setPassword(''); setEmployeeCode('');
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
      <label htmlFor="new-user-email">Email (required)</label>
      <input id="new-user-email" type="email" required value={email} onChange={e => setEmail(e.target.value)} />
      <label htmlFor="new-user-login">Login User ID</label>
      <input id="new-user-login" type="text" maxLength="64" value={loginId} onChange={e => setLoginId(e.target.value)} placeholder="e.g. HR Admin / Employee Admin" />
      <label htmlFor="new-user-password">Temporary password</label>
      <input id="new-user-password" type="password" minLength="12" required value={password} onChange={e => setPassword(e.target.value)} />
      <label htmlFor="new-user-role">Role</label>
      <select id="new-user-role" value={role} onChange={e => { const next = e.target.value; setRole(next); setLoginId(next === 'HR' ? 'HR Admin' : next === 'Employee' ? 'Employee Admin' : ''); }}>
        <option>Employee</option><option>HR</option><option>Management</option><option>Admin</option><option>SuperAdmin</option>
      </select>
      {role === 'Employee' && <><label htmlFor="new-user-code">Employee Code</label>
        <input id="new-user-code" required value={employeeCode} onChange={e => setEmployeeCode(e.target.value)} /></>}
      <button type="submit" disabled={busy}>{busy ? 'Creating…' : 'Create account'}</button>
    </form>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
    <h3>Existing accounts</h3>
    <div className="user-list">{items.map(user => <article key={user.id}>
      <strong>{user.userName || user.email}</strong><p>{user.email} · {(user.roles || []).join(', ')} · {user.employee?.employeeCode || 'No employee link'} · {user.isLocked ? 'Inactive' : 'Active'}</p>
      <label>Change role</label>
      <select value={user.roles?.[0] || 'Employee'} onChange={e => changeRole(user, e.target.value)}>
        <option>Employee</option><option>HR</option><option>Management</option><option>Admin</option><option>SuperAdmin</option>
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
  const [leaveType, setLeaveType] = useState('PL');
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
      <p>Requests go to your Reporting Manager first, then HR. Without an assigned manager, requests go directly to HR.</p>
    </div>
    <form onSubmit={apply}>
      <label htmlFor="leave-type">Leave type</label>
      <select id="leave-type" value={leaveType} onChange={e => setLeaveType(e.target.value)}>
        <option value="PL">PL — Privilege Leave</option><option value="CL">CL — Casual Leave</option>
        <option value="SL">SL — Sick Leave</option><option value="C-off">C-off — Compensatory Off</option>
        <option value="LWP">LWP — Leave Without Pay</option>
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
      {item.managerReviewerComment && <small>Manager review: {item.managerReviewerComment}</small>}{item.reviewerComment && <small>HR review: {item.reviewerComment}</small>}{item.status === 'PendingManager' && <small>Awaiting Reporting Manager review</small>}{item.status === 'PendingHR' && <small>Awaiting HR final decision</small>}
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
    <div><p className="eyebrow">REPORTING MANAGER / HR</p><h2>Leave approvals</h2><p>Managers review direct reports first. HR completes final approval or rejection.</p></div>
    {error && <p className="message error" role="alert">{error}</p>}
    {message && <p className="message success" role="status">{message}</p>}
    {items.map(item => <article key={item.id}>
      <strong>{item.employeeName} ({item.employeeCode}) · {item.leaveType}</strong>
      <p>{item.startDate} to {item.endDate} · {item.status === 'PendingManager' ? 'Awaiting Manager' : item.status === 'PendingHR' ? 'Awaiting HR' : item.status}</p><p>{item.reason}</p>
      {item.status === 'PendingManager' || item.status === 'PendingHR' || item.status === 'Pending' ? <div className="leave-actions">
        <button type="button" disabled={busyId === item.id} onClick={() => decide(item, 'Approved')}>Approve</button>
        <button type="button" disabled={busyId === item.id} onClick={() => decide(item, 'Rejected')}>Reject</button>
      </div> : null}
      {item.managerReviewerComment && <small>Manager review: {item.managerReviewerComment}</small>}{item.reviewerComment && <small>HR review: {item.reviewerComment}</small>}
    </article>)}
  </section>;
}


function AttendanceEmployee() {
  const [items, setItems] = useState([]);
  const [error, setError] = useState('');
  useEffect(() => {
    fetch(`${apiBase}/api/attendance/mine`, { credentials: 'include' })
      .then(async r => { const d = await r.json().catch(() => []); if (!r.ok) throw new Error(d.message || 'Attendance unavailable.'); setItems(d); })
      .catch(e => setError(e.message));
  }, []);
  return <section className="import-panel leave-list"><p className="eyebrow">ATTENDANCE</p><h2>My attendance</h2>
    {error && <p className="message error">{error}</p>}
    {items.map(x => <article key={x.id}><strong>{x.attendanceDate} · {x.status}</strong><p>{x.inTime || '—'} to {x.outTime || '—'} · {x.source}</p></article>)}
    {!error && items.length === 0 && <p>No attendance records found for the recent period.</p>}
  </section>;
}

function AttendanceDailyDetail({ date, employees, department }) {
  const [employeeId, setEmployeeId] = useState('');
  const [items, setItems] = useState([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [range, setRange] = useState(null);
  async function load() {
    if (!date) return;
    setBusy(true); setError('');
    try {
      const [year, month] = date.split('-').map(Number);
      const from = date.slice(0,7) + '-01';
      const to = date.slice(0,7) + '-' + String(new Date(year, month, 0).getDate()).padStart(2, '0');
      const query = new URLSearchParams({ from, to });
      if (employeeId) query.set('employeeId', employeeId);
      if (department) query.set('department', department);
      const response = await fetch(apiBase + '/api/attendance/daily-detail?' + query.toString(), { credentials: 'include' });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Could not load daily attendance detail.');
      setItems(data.items || []); setRange({ from: data.from, to: data.to });
    } catch (e) { setError(e.message); }
    finally { setBusy(false); }
  }
  useEffect(() => { setEmployeeId(''); }, [department]);
  useEffect(() => { load(); }, [date, employeeId, department]);
  const fmtMinutes = value => value == null ? '—' : Math.floor(value / 60) + 'h ' + (value % 60) + 'm';
  return <div className="leave-list">
    <div className="section-heading"><h3>Employee-wise daily detail {range ? '(' + range.from + ' to ' + range.to + ')' : ''}</h3>
      <div><select aria-label="Filter employee detail" value={employeeId} onChange={e => setEmployeeId(e.target.value)}>
        <option value="">All employees</option>{employees.map(e => <option key={e.id} value={e.id}>{e.employeeCode} — {e.fullName}</option>)}
      </select> <button type="button" onClick={() => window.print()} disabled={!items.length}>Print / Save PDF</button></div>
    </div>
    {busy && <p>Loading daily details…</p>}{error && <p className="message error">{error}</p>}
    {!busy && items.length === 0 && <p>No attendance records found for this month.</p>}
    {items.map(employee => <article key={employee.id}>
      <strong>{employee.employeeCode} — {employee.employeeName}</strong>
      <div className="table-wrap"><table><thead><tr><th>Date</th><th>Status</th><th>Shift</th><th>In</th><th>Out</th><th>Late</th><th>Early</th><th>Net Hours</th></tr></thead>
        <tbody>{employee.days.map(day => <tr key={day.id}>
          <td>{day.attendanceDate}</td><td>{day.status}</td><td>{day.shiftName || '—'}</td>
          <td>{day.inTime || '—'}</td><td>{day.outTime || '—'}</td>
          <td>{day.lateComing ? 'Yes' : '—'}</td><td>{day.earlyLeaving ? 'Yes' : '—'}</td>
          <td>{fmtMinutes(day.netWorkingMinutes)}</td>
        </tr>)}</tbody>
      </table></div>
    </article>)}
  </div>;
}

function AttendanceAdmin({ csrfToken }) {
  const [employees, setEmployees] = useState([]);
  const [assignments, setAssignments] = useState([]);
  const [items, setItems] = useState([]);
  const [monthlySummary, setMonthlySummary] = useState([]);
  const [summaryRange, setSummaryRange] = useState(null);
  const [department, setDepartment] = useState("");
  const [employeeId, setEmployeeId] = useState('');
  const [date, setDate] = useState(new Date().toISOString().slice(0,10));
  const [status, setStatus] = useState('Present');
  const [inTime, setInTime] = useState('09:00');
  const [outTime, setOutTime] = useState('18:00');
  const [note, setNote] = useState('');
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  async function load() {
    const [year, month] = date.split('-').map(Number);
    const monthStart = `${date.slice(0,7)}-01`;
    const monthEnd = `${date.slice(0,7)}-${String(new Date(year, month, 0).getDate()).padStart(2, '0')}`;
    const [er, ar, sr, mr] = await Promise.all([
      fetch(`${apiBase}/api/employees?pageSize=200`, { credentials: 'include' }),
      fetch(`${apiBase}/api/attendance?date=${date}`, { credentials: 'include' }),
      fetch(`${apiBase}/api/shifts/assignments?date=${date}`, { credentials: 'include' }),
      fetch(`${apiBase}/api/attendance/monthly-summary?from=${monthStart}&to=${monthEnd}${department ? `&department=${encodeURIComponent(department)}` : ""}`, { credentials: 'include' })
    ]);
    if (!er.ok || !ar.ok || !sr.ok || !mr.ok) throw new Error('Could not load employees, attendance, shifts or monthly summary.');
    const employeePage = await er.json(); let e = employeePage.items || [];
    const totalEmployees = employeePage.total || e.length;
    for (let page = 2; e.length < totalEmployees; page++) {
      const pageResponse = await fetch(`${apiBase}/api/employees?page=${page}&pageSize=200`, { credentials: 'include' });
      if (!pageResponse.ok) throw new Error('Could not load all employees.');
      const nextPage = await pageResponse.json();
      if (!nextPage.items?.length) break;
      e = e.concat(nextPage.items);
    }
    const a = await ar.json();
    const monthly = await mr.json();
    setEmployees(e); setItems(a.items || []); setAssignments(await sr.json());
    setMonthlySummary(monthly.items || []); setSummaryRange({ from: monthly.from, to: monthly.to });
    if (!employeeId && e.length) { const first = department ? e.find(x => x.department === department) : e[0]; setEmployeeId(first ? String(first.id) : ''); }
  }
  useEffect(() => { load().catch(e => setError(e.message)); }, [date, department]);
  async function exportMonthlySummary() {
    setError('');
    try {
      const [year, month] = date.split('-').map(Number);
      const from = `${date.slice(0,7)}-01`;
      const to = `${date.slice(0,7)}-${String(new Date(year, month, 0).getDate()).padStart(2, '0')}`;
      const response = await fetch(`${apiBase}/api/attendance/monthly-summary/export?from=${from}&to=${to}${department ? `&department=${encodeURIComponent(department)}` : ""}`, { credentials: 'include' });
      if (!response.ok) {
        const data = await response.json().catch(() => ({}));
        throw new Error(data.message || 'Excel export failed.');
      }
      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `Vemed_Attendance_${from}_${to}.xlsx`;
      document.body.appendChild(link); link.click(); link.remove();
      URL.revokeObjectURL(url);
    } catch (e) { setError(e.message); }
  }
  async function save(event) {
    event.preventDefault(); setError(''); setMessage('');
    try {
      const response = await fetch(`${apiBase}/api/attendance/${employeeId}/${date}`, {
        method: 'PUT', credentials: 'include',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken },
        body: JSON.stringify({ status, inTime: ['Absent','Leave','Holiday','WeeklyOff'].includes(status) ? null : inTime || null,
          outTime: ['Absent','Leave','Holiday','WeeklyOff'].includes(status) ? null : outTime || null, note })
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || 'Attendance save failed.');
      setMessage('Attendance saved.'); await load();
    } catch (e) { setError(e.message); }
  }
  return <section className="import-panel"><p className="eyebrow">HR ATTENDANCE REGISTER</p><h2>Daily attendance</h2>
    <div className="filter-row"><label htmlFor="att-department">Department filter</label><select id="att-department" value={department} onChange={e => { setDepartment(e.target.value); setEmployeeId(""); }}><option value="">All departments</option>{[...new Set(employees.map(e => e.department).filter(Boolean))].sort().map(d => <option key={d} value={d}>{d}</option>)}</select></div>
    <form onSubmit={save}>
      <label htmlFor="att-date">Attendance date</label><input id="att-date" type="date" value={date} onChange={e => setDate(e.target.value)} required />
      <label htmlFor="att-employee">Employee</label><select id="att-employee" value={employeeId} onChange={e => setEmployeeId(e.target.value)} required>
        {employees.filter(e => !department || e.department === department).map(e => <option key={e.id} value={e.id}>{e.employeeCode} — {e.fullName}</option>)}</select>
      <label htmlFor="att-status">Status</label><select id="att-status" value={status} onChange={e => setStatus(e.target.value)}>
        <option>Present</option><option>Absent</option><option>HalfDay</option><option>Leave</option><option>Holiday</option><option>WeeklyOff</option>
      </select>
      {!['Absent','Leave','Holiday','WeeklyOff'].includes(status) && <>
        <label htmlFor="att-in">In time</label><input id="att-in" type="time" value={inTime} onChange={e => setInTime(e.target.value)} />
        <label htmlFor="att-out">Out time</label><input id="att-out" type="time" value={outTime} onChange={e => setOutTime(e.target.value)} />
      </>}
      <label htmlFor="att-note">Note</label><input id="att-note" maxLength="500" value={note} onChange={e => setNote(e.target.value)} />
      <button type="submit" disabled={!employeeId}>Save attendance</button>
    </form>
    {error && <p className="message error">{error}</p>}{message && <p className="message success">{message}</p>}
    <div className="leave-list"><div className="section-heading"><h3>Monthly attendance summary {summaryRange ? `(${summaryRange.from} to ${summaryRange.to})` : ''}</h3><button type="button" onClick={exportMonthlySummary} disabled={!monthlySummary.length}>Export Excel</button></div>
      <div className="table-wrap"><table><thead><tr><th>Employee</th><th>Present</th><th>Half Day</th><th>Absent</th><th>Leave</th><th>Late</th><th>Early Leave</th><th>Net Hours</th></tr></thead>
        <tbody>{monthlySummary.map(x => <tr key={x.id}><td>{x.employeeCode} — {x.employeeName}{x.department ? ` · ${x.department}` : ""}</td><td>{x.present}</td><td>{x.halfDay}</td><td>{x.absent}</td><td>{x.leave}</td><td>{x.lateComing}</td><td>{x.earlyLeaving}</td><td>{Math.floor(x.netWorkingMinutes / 60)}h {x.netWorkingMinutes % 60}m</td></tr>)}</tbody>
      </table></div>
    </div>
    <AttendanceDailyDetail date={date} employees={employees.filter(e => !department || e.department === department)} department={department} />
    <div className="leave-list"><h3>Records for {date}</h3>{items.filter(x => !department || employees.some(e => e.id === x.employeeId && e.department === department)).map(x => {
      const shift = assignments.find(a => a.employeeId === x.employeeId);
      const toMinutes = value => { if (!value) return null; const parts = value.slice(0,5).split(':').map(Number); return parts[0] * 60 + parts[1]; };
      const actualMinutes = toMinutes(x.inTime);
      const actualOutMinutes = toMinutes(x.outTime);
      const expectedMinutes = shift ? toMinutes(shift.startTime) : null;
      const expectedEndMinutes = shift ? toMinutes(shift.endTime) : null;
      const overnight = !!shift && expectedEndMinutes <= expectedMinutes;
      const scheduledEnd = shift ? expectedEndMinutes + (overnight ? 1440 : 0) : null;
      const adjustedOut = actualOutMinutes !== null && actualMinutes !== null && actualOutMinutes < actualMinutes ? actualOutMinutes + 1440 : actualOutMinutes;
      const late = actualMinutes !== null && expectedMinutes !== null && actualMinutes > expectedMinutes + (shift.graceMinutes || 0);
      const early = adjustedOut !== null && scheduledEnd !== null && adjustedOut < scheduledEnd;
      const workedMinutes = adjustedOut !== null && actualMinutes !== null ? Math.max(0, adjustedOut - actualMinutes - (shift?.breakMinutes || 0)) : null;
      const hours = workedMinutes === null ? null : `${Math.floor(workedMinutes / 60)}h ${workedMinutes % 60}m`;
      return <article key={x.id}>
        <strong>{x.employeeCode} — {x.employeeName}</strong><p>{x.status} · {x.inTime || '—'} to {x.outTime || '—'}</p>
        <small>{shift ? `Assigned shift: ${shift.shiftName} (${shift.startTime}–${shift.endTime}${overnight ? ' next day' : ''}), grace ${shift.graceMinutes} min, break ${shift.breakMinutes} min` : 'No shift assigned for this date'}</small>
        {late && <p className="message error">Late arrival · Expected by {shift.startTime} + {shift.graceMinutes} min grace</p>}
        {early && <p className="message error">Early leaving · Scheduled end {shift.endTime}</p>}
        {hours !== null && <p><strong>Net working time:</strong> {hours}</p>}
      </article>;
    })}</div>
  </section>;
}

function ShiftManagement({ csrfToken }) {
  const [shifts, setShifts] = useState([]);
  const [employees, setEmployees] = useState([]);
  const [name, setName] = useState('General');
  const [start, setStart] = useState('09:00');
  const [end, setEnd] = useState('18:00');
  const [breakMinutes, setBreakMinutes] = useState('60');
  const [graceMinutes, setGraceMinutes] = useState('10');
  const [employeeId, setEmployeeId] = useState('');
  const [shiftId, setShiftId] = useState('');
  const [effectiveFrom, setEffectiveFrom] = useState(new Date().toISOString().slice(0,10));
  const [effectiveTo, setEffectiveTo] = useState('');
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  async function load() {
    const [sr, er] = await Promise.all([
      fetch(`${apiBase}/api/shifts`, { credentials: 'include' }),
      fetch(`${apiBase}/api/employees?pageSize=200`, { credentials: 'include' })
    ]);
    if (!sr.ok || !er.ok) throw new Error('Could not load shifts or employees.');
    let s = await sr.json(); const employeePage = await er.json(); const e = employeePage.items || [];
    // Ensure the company-provided shift master exists without overwriting existing shifts.
    const defaults = [
      { name: 'G', startTime: '09:00', endTime: '17:30' },
      { name: 'A', startTime: '07:00', endTime: '15:15' },
      { name: 'B', startTime: '15:00', endTime: '23:15' },
      { name: 'C', startTime: '23:00', endTime: '07:15' },
      { name: 'M', startTime: '07:00', endTime: '19:00' },
      { name: 'E', startTime: '19:00', endTime: '07:00' }
    ];
    const existing = new Set(s.map(item => String(item.name || '').trim().toUpperCase()));
    for (const item of defaults) {
      if (!existing.has(item.name)) {
        await post('/api/shifts', { ...item, breakMinutes: 0, graceMinutes: 0 });
      }
    }
    if (defaults.some(item => !existing.has(item.name))) {
      const refreshed = await fetch(`${apiBase}/api/shifts`, { credentials: 'include' });
      if (!refreshed.ok) throw new Error('Could not refresh the default shift master.');
      s = await refreshed.json();
    }
    const assignmentResponse = await fetch(`${apiBase}/api/shifts/assignments`, { credentials: 'include' });
    if (!assignmentResponse.ok) throw new Error('Could not load employee shift history.');
    setAssignments(await assignmentResponse.json());
    setShifts(s); setEmployees(e);
    if (!shiftId && s.length) setShiftId(String(s[0].id));
    if (!employeeId && e.length) setEmployeeId(String(e[0].id));
  }
  useEffect(() => { load().catch(e => setError(e.message)); }, []);
  async function post(url, body) {
    const response = await fetch(`${apiBase}${url}`, { method: 'POST', credentials: 'include',
      headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrfToken }, body: JSON.stringify(body) });
    const data = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(data.message || 'Operation failed.');
    return data;
  }
  async function create(event) {
    event.preventDefault(); setError(''); setMessage('');
    try { await post('/api/shifts', { name, startTime: start, endTime: end, breakMinutes: Number(breakMinutes), graceMinutes: Number(graceMinutes) });
      setMessage('Shift created.'); await load(); }
    catch(e) { setError(e.message); }
  }
  async function assign(event) {
    event.preventDefault(); setError(''); setMessage('');
    try { await post('/api/shifts/assignments', { employeeId: Number(employeeId), workShiftId: Number(shiftId), effectiveFrom, effectiveTo: effectiveTo || null });
      setMessage('Shift assigned to employee.'); await load(); }
    catch(e) { setError(e.message); }
  }
  return <section className="import-panel"><p className="eyebrow">SHIFT MANAGEMENT</p><h2>Work shifts</h2>
    <form onSubmit={create}><h3>Create shift</h3>
      <label htmlFor="shift-name">Shift name</label><input id="shift-name" value={name} onChange={e=>setName(e.target.value)} required />
      <label htmlFor="shift-start">Start</label><input id="shift-start" type="time" value={start} onChange={e=>setStart(e.target.value)} required />
      <label htmlFor="shift-end">End</label><input id="shift-end" type="time" value={end} onChange={e=>setEnd(e.target.value)} required />
      <label htmlFor="shift-break">Break minutes</label><input id="shift-break" type="number" min="0" max="240" value={breakMinutes} onChange={e=>setBreakMinutes(e.target.value)} />
      <label htmlFor="shift-grace">Grace minutes</label><input id="shift-grace" type="number" min="0" max="120" value={graceMinutes} onChange={e=>setGraceMinutes(e.target.value)} />
      <button type="submit">Create shift</button>
    </form>
    <form onSubmit={assign}><h3>Assign shift</h3>
      <label htmlFor="shift-employee">Employee</label><select id="shift-employee" value={employeeId} onChange={e=>setEmployeeId(e.target.value)}>{employees.map(e=><option key={e.id} value={e.id}>{e.employeeCode} — {e.fullName}</option>)}</select>
      <label htmlFor="shift-choice">Shift</label><select id="shift-choice" value={shiftId} onChange={e=>setShiftId(e.target.value)}>{shifts.map(s=><option key={s.id} value={s.id}>{s.name} ({s.startTime}–{s.endTime})</option>)}</select>
      <label htmlFor="shift-effective">Effective from</label><input id="shift-effective" type="date" value={effectiveFrom} onChange={e=>setEffectiveFrom(e.target.value)} required />
      <label htmlFor="shift-effective-to">Effective to (optional)</label><input id="shift-effective-to" type="date" min={effectiveFrom} value={effectiveTo} onChange={e=>setEffectiveTo(e.target.value)} />
      <small>Leave blank for an ongoing assignment. Overlapping date ranges are rejected by the server.</small>
      <button type="submit" disabled={!employeeId || !shiftId || (effectiveTo && effectiveTo < effectiveFrom)}>Assign shift</button>
    </form>
    {error && <p className="message error">{error}</p>}{message && <p className="message success">{message}</p>}
    <div className="leave-list"><h3>Employee shift history</h3>
      {assignments.length ? assignments.map(item => <article key={item.id}>
        <strong>{item.employeeCode} — {item.employeeName}</strong>
        <p>{item.shiftName} · {item.startTime}–{item.endTime}</p>
        <small>Effective: {item.effectiveFrom} to {item.effectiveTo || 'No end date'}</small>
      </article>) : <p>No shift assignments found.</p>}
    </div>
  </section>;
}


function PayrollWorkspace({ csrfToken, roles }) {
  const [employees, setEmployees] = useState([]);
  const [entries, setEntries] = useState([]);
  const [attendanceSummary, setAttendanceSummary] = useState([]);
  const [attendanceReviewed, setAttendanceReviewed] = useState(false);
  const [payslips, setPayslips] = useState([]);
  const [year, setYear] = useState(new Date().getFullYear());
  const [month, setMonth] = useState(new Date().getMonth()+1);
  const [employeeId, setEmployeeId] = useState('');
  const [effectiveFrom, setEffectiveFrom] = useState(new Date().toISOString().slice(0,10));
  const [basic, setBasic] = useState('0');
  const [hra, setHra] = useState('0');
  const [allowances, setAllowances] = useState('0');
  const [fixedDeductions, setFixedDeductions] = useState('0');
  const [payrollInputs, setPayrollInputs] = useState({});
  function updatePayrollInput(id, field, value) {
    setPayrollInputs(current => ({
      ...current,
      [id]: { payableDays: String(new Date(year, month, 0).getDate()), pf: '0', esi: '0', pt: '0', tds: '0', ...(current[id] || {}), [field]: value }
    }));
  }
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const isEmployee = roles.includes('Employee');
  const canManage = roles.some(x => ['HR','Admin','SuperAdmin'].includes(x));
  const canApprove = roles.some(x => ['Management','SuperAdmin'].includes(x));
  const canHrReview = roles.some(x => ['HR','SuperAdmin'].includes(x));
  const activeEmployeeCount = employees.filter(e => e.isActive).length;
  const attendanceSummaryMissingCount = employees.filter(e => e.isActive && !attendanceSummary.some(a => a.id === e.id)).length;
  async function load() {
    if (isEmployee) {
      const r = await fetch(`${apiBase}/api/payroll/mine`, { credentials: 'include' });
      const d = await r.json().catch(() => []);
      if (!r.ok) throw new Error(d.message || 'Could not load payslips.');
      setPayslips(d);
    }
    if (canManage || canApprove) {
      const [pr, ar, firstEmployeeResponse] = await Promise.all([
        fetch(`${apiBase}/api/payroll/${year}/${month}`, { credentials: 'include' }),
        fetch(`${apiBase}/api/payroll/${year}/${month}/attendance-summary`, { credentials: 'include' }),
        fetch(`${apiBase}/api/employees?page=1&pageSize=200`, { credentials: 'include' })
      ]);
      if (!pr.ok || !ar.ok || !firstEmployeeResponse.ok) throw new Error('Could not load payroll, employees or monthly attendance summary.');
      const firstEmployeePage = await firstEmployeeResponse.json();
      const e = [...(firstEmployeePage.items || [])];
      const totalEmployeePages = Math.ceil((firstEmployeePage.total || e.length) / 200);
      for (let page = 2; page <= totalEmployeePages; page++) {
        const employeeResponse = await fetch(`${apiBase}/api/employees?page=${page}&pageSize=200`, { credentials: 'include' });
        if (!employeeResponse.ok) throw new Error('Could not load all employees for payroll.');
        const employeePage = await employeeResponse.json();
        e.push(...(employeePage.items || []));
      }
      setEmployees(e); setEntries(await pr.json());
      const attendanceData = await ar.json(); setAttendanceSummary(attendanceData.items || []);
      const monthDays = new Date(year, month, 0).getDate();
      setPayrollInputs(current => {
        const next = { ...current };
        e.filter(item => item.isActive).forEach(item => {
          next[item.id] = { payableDays: String(monthDays), pf: '0', esi: '0', pt: '0', tds: '0', ...(current[item.id] || {}) };
        });
        return next;
      });
      if (!employeeId && e.length) setEmployeeId(String(e[0].id));
    }
  }
  useEffect(() => { setAttendanceReviewed(false); load().catch(e => setError(e.message)); }, [year,month]);
  async function send(url, body, method='POST') {
    const r=await fetch(`${apiBase}${url}`,{method,credentials:'include',headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrfToken},body:JSON.stringify(body)});
    const d=await r.json().catch(()=>({}));
    if(!r.ok) throw new Error(d.message || d.errors?.join(', ') || 'Payroll operation failed.');
    return d;
  }
  async function saveSalary(event) {
    event.preventDefault();setError('');setMessage('');
    const selectedEmployee = employees.find(e => String(e.id) === String(employeeId) && e.isActive);
    const amounts = { basicMonthly: Number(basic), hraMonthly: Number(hra),
      otherAllowancesMonthly: Number(allowances), otherDeductionsMonthly: Number(fixedDeductions) };
    if (!selectedEmployee) { setError('Select an active employee before saving the salary structure.'); return; }
    if (!effectiveFrom) { setError('Effective From date is required.'); return; }
    if (Object.values(amounts).some(value => !Number.isFinite(value) || value < 0 || value > 100000000)) {
      setError('Salary amounts must be valid values between 0 and 100,000,000.'); return;
    }
    if (amounts.otherDeductionsMonthly > amounts.basicMonthly + amounts.hraMonthly + amounts.otherAllowancesMonthly) {
      setError('Fixed deductions cannot exceed fixed monthly earnings.'); return;
    }
    try { await send('/api/payroll/salary-structures',{employeeId:Number(employeeId),effectiveFrom,effectiveTo:null,...amounts});
      setMessage('Salary structure saved.'); }
    catch(e){setError(e.message);}
  }
  async function generate(event) {
    event.preventDefault();setError('');setMessage('');
    try {
      const activeEmployees = employees.filter(e=>e.isActive);
      const missingAttendance = activeEmployees.filter(e => !attendanceSummary.some(a => a.id === e.id));
      if (missingAttendance.length) {
        const codes = missingAttendance.slice(0, 10).map(e => e.employeeCode).join(', ');
        throw new Error(`Attendance summary is missing for ${missingAttendance.length} employee(s): ${codes}${missingAttendance.length > 10 ? ', …' : ''}. Refresh payroll data before generating drafts.`);
      }
      const monthDays = new Date(year, month, 0).getDate();
      const items = activeEmployees.map(e => {
        const input = payrollInputs[e.id] || {};
        const values = {
          payableDays: Number(input.payableDays),
          pfDeduction: Number(input.pf),
          esiDeduction: Number(input.esi),
          professionalTax: Number(input.pt),
          tdsDeduction: Number(input.tds)
        };
        if (!Number.isFinite(values.payableDays) || values.payableDays < 0 || values.payableDays > monthDays)
          throw new Error(`${e.employeeCode}: payable days must be between 0 and ${monthDays}.`);
        for (const [label, value] of [['PF', values.pfDeduction], ['ESI', values.esiDeduction],
          ['Professional tax', values.professionalTax], ['TDS', values.tdsDeduction]]) {
          if (!Number.isFinite(value) || value < 0)
            throw new Error(`${e.employeeCode}: ${label} must be a valid non-negative amount.`);
        }
        return { employeeId: e.id, ...values };
      });
      const d=await send(`/api/payroll/${year}/${month}/generate`,{items,attendanceReviewed});
      setMessage(`Created ${d.created} draft payroll entries. Please review every amount.`);await load();
    } catch(e){setError(e.message);}
  }
  async function transition(id, action) {
    setError('');setMessage('');
    try { await send(`/api/payroll/${id}/${action}`,{},'PUT');setMessage(`Payroll ${action} completed.`);await load(); }
    catch(e){setError(e.message);}
  }
  return <section className="import-panel payroll-workspace"><p className="eyebrow">PAYROLL & COMPENSATION</p><h2>Monthly payroll</h2>
    {error && <p className="message error">{error}</p>}{message && <p className="message success">{message}</p>}
    {isEmployee && <><h3>My finalized payslips</h3>{payslips.map((p,i)=><article key={i}><strong>{p.payrollMonth}/{p.payrollYear} · Net ₹{p.netPay}</strong><p>Gross ₹{p.grossPay} · Deductions ₹{p.totalDeductions} · Payable days {p.payableDays}/{p.calendarDays}</p><small>Basic ₹{p.basicPay} · HRA ₹{p.hraPay} · Allowances ₹{p.otherAllowances}</small></article>)}</>}
    {canManage && <>
      <form onSubmit={saveSalary}><h3>Set monthly salary structure</h3>
        <label>Employee</label><select value={employeeId} onChange={e=>setEmployeeId(e.target.value)}>{employees.filter(e=>e.isActive).map(e=><option key={e.id} value={e.id}>{e.employeeCode} — {e.fullName}</option>)}</select>
        <label>Effective from</label><input type="date" value={effectiveFrom} onChange={e=>setEffectiveFrom(e.target.value)} required/>
        <label>Basic monthly</label><input type="number" min="0" step="0.01" value={basic} onChange={e=>setBasic(e.target.value)}/>
        <label>HRA monthly</label><input type="number" min="0" step="0.01" value={hra} onChange={e=>setHra(e.target.value)}/>
        <label>Other allowances</label><input type="number" min="0" step="0.01" value={allowances} onChange={e=>setAllowances(e.target.value)}/>
        <label>Fixed other deductions</label><input type="number" min="0" step="0.01" value={fixedDeductions} onChange={e=>setFixedDeductions(e.target.value)}/>
        <button type="submit" disabled={!employeeId}>Save salary structure</button>
      </form>
      <h3>Attendance review · {month}/{year}</h3>
      <p>Check missing attendance and approved leave before entering payable days. Leave categories are shown separately; Annual/Sick leave is not automatically treated as paid because company policy must be confirmed.</p>
      {attendanceSummary.map(a=><article key={a.id}>
        <strong>{a.employeeCode} — {a.fullName}</strong>
        <small>Present {a.present} · Half day {a.halfDay} · Absent {a.absent} · Attendance leave {a.leave} · Holiday {a.holiday} · Weekly off {a.weeklyOff}</small>
        <small>Approved leave days — PL {a.approvedPLDays} · CL {a.approvedCLDays} · SL {a.approvedSLDays} · C-off {a.approvedCOffDays} · LWP {a.approvedLWPDays}</small>
        <small>Recorded {a.recordedDays}/{a.calendarDays} · Unrecorded calendar days {a.missingDays} (may include weekly offs/holidays) · Worked-day equivalent {a.workedDayEquivalent}</small>
        {a.missingDays > 0 && <small className="message error">Unrecorded days may include weekly offs/holidays; verify against the shift roster before payroll generation.</small>}
      </article>)}
      <form onSubmit={generate}><h3>Generate monthly draft</h3>
        <div className="payroll-toolbar">
          <label>Payroll year<select value={year} onChange={e=>setYear(Number(e.target.value))}>{Array.from({length:12},(_,i)=>new Date().getFullYear()-5+i).map(y=><option key={y} value={y}>{y}</option>)}</select></label>
          <label>Payroll month<select value={month} onChange={e=>setMonth(Number(e.target.value))}>{['January','February','March','April','May','June','July','August','September','October','November','December'].map((name,i)=><option key={name} value={i+1}>{name}</option>)}</select></label>
        </div>
        <p>Enter payable days and deductions separately for each employee. Defaults are full calendar-month days and zero deductions.</p>
        {attendanceSummaryMissingCount > 0 && <p className="message error" role="alert">Cannot generate payroll: attendance summary missing for {attendanceSummaryMissingCount} of {activeEmployeeCount} active employees. Refresh payroll data and verify the summary.</p>}
        <label className="checkbox-row"><input type="checkbox" checked={attendanceReviewed} onChange={event=>setAttendanceReviewed(event.target.checked)}/> I confirm attendance, missing days and approved leave have been reviewed for this payroll month.</label>
        {employees.filter(e=>e.isActive).map(e => {
          const input = payrollInputs[e.id] || { payableDays: String(new Date(year, month, 0).getDate()), pf:'0', esi:'0', pt:'0', tds:'0' };
          const attendance = attendanceSummary.find(item => item.id === e.id);
          return <article key={e.id} className="payroll-input-row">
            <strong>{e.employeeCode} — {e.fullName}</strong>
            {attendance ? <small>Attendance check: Present {attendance.present} · Half day {attendance.halfDay} · Absent {attendance.absent} · Leave {attendance.leave} · Holiday {attendance.holiday} · Weekly off {attendance.weeklyOff} · Approved leave {attendance.approvedLeaveDays} · Unrecorded {attendance.missingDays}</small> : <small className="message error">Attendance summary unavailable for this employee. Refresh and verify before entering payable days.</small>}
            <label>Payable days</label><input aria-label={e.employeeCode + ' payable days'} type="number" min="0" max={new Date(year, month, 0).getDate()} step="0.5" value={input.payableDays} onChange={event=>updatePayrollInput(e.id,'payableDays',event.target.value)}/>
            <label>PF</label><input aria-label={e.employeeCode + ' PF'} type="number" min="0" step="0.01" value={input.pf} onChange={event=>updatePayrollInput(e.id,'pf',event.target.value)}/>
            <label>ESI</label><input aria-label={e.employeeCode + ' ESI'} type="number" min="0" step="0.01" value={input.esi} onChange={event=>updatePayrollInput(e.id,'esi',event.target.value)}/>
            <label>Professional tax</label><input aria-label={e.employeeCode + ' professional tax'} type="number" min="0" step="0.01" value={input.pt} onChange={event=>updatePayrollInput(e.id,'pt',event.target.value)}/>
            <label>TDS</label><input aria-label={e.employeeCode + ' TDS'} type="number" min="0" step="0.01" value={input.tds} onChange={event=>updatePayrollInput(e.id,'tds',event.target.value)}/>
          </article>;
        })}
        <button type="submit" disabled={!activeEmployeeCount || !attendanceReviewed || attendanceSummaryMissingCount > 0}>Generate draft for active employees</button>
      </form>
      <small>PF, ESI, professional tax and TDS remain manual values. Validate statutory eligibility and rates with your payroll accountant before approval; this screen does not calculate legal deductions automatically.</small>
    </>}
    {(canManage || canApprove) && <><h3>Payroll register {month}/{year}</h3>{entries.map(p=><article key={p.id}>
      <strong>{p.employeeCode} — {p.fullName}</strong><p>Gross ₹{p.grossPay} · Deduction ₹{p.totalDeductions} · Net ₹{p.netPay} · {p.status}</p>
      <small>Days: {p.payableDays}/{p.calendarDays} · Basic ₹{p.basicPay} · HRA ₹{p.hraPay} · Allowances ₹{p.otherAllowances}</small>
      <small>Other ₹{p.otherDeductions} · PF ₹{p.pfDeduction} · ESI ₹{p.esiDeduction} · PT ₹{p.professionalTax} · TDS ₹{p.tdsDeduction}</small>
      {p.status==='Draft' && canHrReview && <button type="button" onClick={()=>transition(p.id,'hr-review')}>HR Review</button>}
      {p.status==='HRReviewed' && canApprove && <button type="button" onClick={()=>transition(p.id,'approve')}>Management Approve</button>}
      {p.status==='Approved' && roles.some(x => ['Admin','SuperAdmin'].includes(x)) && <button type="button" onClick={()=>transition(p.id,'finalize')}>Finalize</button>}
    </article>)}</>}
  </section>;
}


function NotificationInbox({ csrfToken }) {
  const [items,setItems]=useState([]);
  const [error,setError]=useState('');
  async function load(){
    const r=await fetch(`${apiBase}/api/notifications?unreadOnly=false&pageSize=20`,{credentials:'include'});
    if(!r.ok) throw new Error('Notifications unavailable.');
    const d=await r.json();setItems(d.items||[]);
  }
  useEffect(()=>{load().catch(e=>setError(e.message));},[]);
  async function markRead(id){
    const r=await fetch(`${apiBase}/api/notifications/${id}/read`,{method:'PUT',credentials:'include',headers:{'X-CSRF-TOKEN':csrfToken}});
    if(r.ok) await load(); else setError('Could not mark notification read.');
  }
  return <section className="import-panel leave-list"><p className="eyebrow">INBOX</p><h2>Notifications</h2>
    {error&&<p className="message error">{error}</p>}
    {items.map(n=><article key={n.id}><strong>{n.title}</strong><p>{n.message}</p><small>{new Date(n.createdUtc).toLocaleString()}</small>
      {!n.readUtc&&<button type="button" onClick={()=>markRead(n.id)}>Mark read</button>}</article>)}
    {!error&&items.length===0&&<p>No notifications.</p>}
  </section>;
}


function HrDashboard() {
  const [data,setData]=useState(null);
  const [error,setError]=useState('');
  useEffect(()=>{
    fetch(`${apiBase}/api/dashboard/summary`,{credentials:'include'})
      .then(async r=>{const d=await r.json().catch(()=>({}));if(!r.ok)throw new Error('Dashboard data unavailable.');setData(d);})
      .catch(e=>setError(e.message));
  },[]);
  return <section className="import-panel"><p className="eyebrow">HR OVERVIEW</p><h2>Management dashboard</h2>
    {error&&<p className="message error">{error}</p>}
    {data&&<div className="metric-grid">{[
      ['Active employees',data.activeEmployees],['Inactive employees',data.inactiveEmployees],
      ['Attendance recorded today',data.attendanceRecordedToday],['Present today',data.presentToday],
      ['Absent today',data.absentToday],['Pending leave',data.pendingLeaveRequests],
      ['Payroll drafts',data.currentMonthDraftPayroll],['Payroll approved',data.currentMonthApprovedPayroll],
      ['Payroll finalized',data.currentMonthFinalizedPayroll]
    ].map(([label,value])=><article key={label}><small>{label}</small><strong>{value}</strong></article>)}</div>}
  </section>;
}


function EmployeeFamily({ csrfToken }) {
  const [items,setItems]=useState([]);
  const [name,setName]=useState('');
  const [relationship,setRelationship]=useState('Spouse');
  const [dob,setDob]=useState('');
  const [phone,setPhone]=useState('');
  const [emergency,setEmergency]=useState(false);
  const [error,setError]=useState('');
  const [message,setMessage]=useState('');
  async function load(){
    const r=await fetch(`${apiBase}/api/self-service/family`,{credentials:'include'});
    const d=await r.json().catch(()=>[]);
    if(!r.ok)throw new Error(d.message||'Could not load family details.');
    setItems(d);
  }
  useEffect(()=>{load().catch(e=>setError(e.message));},[]);
  async function add(event){
    event.preventDefault();setError('');setMessage('');
    const r=await fetch(`${apiBase}/api/self-service/family`,{method:'POST',credentials:'include',
      headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrfToken},
      body:JSON.stringify({fullName:name,relationship,dateOfBirth:dob||null,phone,isEmergencyContact:emergency})});
    const d=await r.json().catch(()=>({}));
    if(!r.ok){setError(d.message||'Could not save dependent.');return;}
    setName('');setPhone('');setDob('');setEmergency(false);setMessage('Family detail saved.');await load();
  }
  async function remove(id){
    const r=await fetch(`${apiBase}/api/self-service/family/${id}`,{method:'DELETE',credentials:'include',headers:{'X-CSRF-TOKEN':csrfToken}});
    if(!r.ok){setError('Could not remove family detail.');return;}await load();
  }
  return <section className="import-panel leave-list"><p className="eyebrow">EMPLOYEE SELF-SERVICE</p><h2>Family details</h2>
    <form onSubmit={add}><label>Full name</label><input value={name} onChange={e=>setName(e.target.value)} required maxLength="160"/>
      <label>Relationship</label><select value={relationship} onChange={e=>setRelationship(e.target.value)}>
        <option>Spouse</option><option>Child</option><option>Parent</option><option>Sibling</option><option>Other</option></select>
      <label>Date of birth</label><input type="date" value={dob} onChange={e=>setDob(e.target.value)}/>
      <label>Phone</label><input type="tel" maxLength="30" value={phone} onChange={e=>setPhone(e.target.value)}/>
      <label><input type="checkbox" checked={emergency} onChange={e=>setEmergency(e.target.checked)}/> Emergency contact</label>
      <button type="submit">Add family member</button>
    </form>
    {error&&<p className="message error">{error}</p>}{message&&<p className="message success">{message}</p>}
    {items.map(x=><article key={x.id}><strong>{x.fullName} · {x.relationship}</strong><p>{x.dateOfBirth||'DOB not provided'} · {x.phone||'No phone'} · {x.isEmergencyContact?'Emergency contact':''}</p><button type="button" onClick={()=>remove(x.id)}>Remove</button></article>)}
  </section>;
}


function EmployeeDocuments({ csrfToken, roles }) {
  const [items,setItems]=useState([]);
  const [file,setFile]=useState(null);
  const [documentType,setDocumentType]=useState('Identity');
  const [queue,setQueue]=useState([]);
  const [error,setError]=useState('');
  const [message,setMessage]=useState('');
  const employee=roles.includes('Employee');
  const reviewer=roles.some(x=>['HR','Admin','SuperAdmin'].includes(x));
  async function load(){
    const calls=[];
    if(employee) calls.push(fetch(`${apiBase}/api/self-service/documents`,{credentials:'include'}));
    if(reviewer) calls.push(fetch(`${apiBase}/api/self-service/documents/review-queue`,{credentials:'include'}));
    const responses=await Promise.all(calls);
    let i=0;
    if(employee){const r=responses[i++];if(!r.ok)throw new Error('Could not load your documents.');setItems(await r.json());}
    if(reviewer){const r=responses[i];if(!r.ok)throw new Error('Could not load document review queue.');setQueue(await r.json());}
  }
  useEffect(()=>{load().catch(e=>setError(e.message));},[]);
  async function upload(event){
    event.preventDefault();if(!file)return;setError('');setMessage('');
    const body=new FormData();body.append('file',file);body.append('documentType',documentType);
    const r=await fetch(`${apiBase}/api/self-service/documents`,{method:'POST',credentials:'include',headers:{'X-CSRF-TOKEN':csrfToken},body});
    const d=await r.json().catch(()=>({}));
    if(!r.ok){setError(d.message||'Upload failed.');return;}
    setMessage('Uploaded to quarantine. HR must complete malware scanning before download.');setFile(null);await load();
  }
  async function review(item,status){
    const r=await fetch(`${apiBase}/api/self-service/documents/${item.id}/review`,{method:'PUT',credentials:'include',
      headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrfToken},body:JSON.stringify({status})});
    const d=await r.json().catch(()=>({}));
    if(!r.ok){setError(d.message||'Review failed.');return;}
    setMessage('Document review status updated.');await load();
  }
  return <section className="import-panel leave-list"><p className="eyebrow">DOCUMENT VAULT</p><h2>Employee documents</h2>
    {error&&<p className="message error">{error}</p>}{message&&<p className="message success">{message}</p>}
    {employee&&<form onSubmit={upload}><label>Document category</label><select value={documentType} onChange={e=>setDocumentType(e.target.value)}>
      <option>Identity</option><option>Address</option><option>Education</option><option>BankProof</option><option>Other</option></select>
      <label>PDF / PNG / JPG (max 5 MB)</label><input type="file" accept=".pdf,.png,.jpg,.jpeg,application/pdf,image/png,image/jpeg" onChange={e=>setFile(e.target.files?.[0]||null)} required/>
      <button type="submit" disabled={!file}>Upload document</button></form>}
    {employee&&<><h3>My uploads</h3>{items.map(x=><article key={x.id}><strong>{x.documentType} · {x.originalFileName}</strong><p>{x.scanStatus} · {(x.sizeBytes/1024).toFixed(0)} KB</p>
      {x.scanStatus==='Clean'&&<a href={`${apiBase}/api/self-service/documents/${x.id}/download`}>Download cleared document</a>}</article>)}</>}
    {reviewer&&<><h3>HR / Management review queue</h3>{queue.map(x=><article key={x.id}><strong>{x.employeeCode} — {x.fullName}</strong><p>{x.documentType} · {x.originalFileName}</p>
      <a href={`${apiBase}/api/self-service/documents/${x.id}/quarantine`}>Download quarantined file for malware scan</a><small>Only mark Clean after a successful scan with the approved endpoint protection tool.</small>
      <div className="leave-actions"><button type="button" onClick={()=>review(x,'Clean')}>Mark Clean</button><button type="button" onClick={()=>review(x,'Rejected')}>Reject</button></div></article>)}</>}
  </section>;
}


function EmployeeBankDetails({ csrfToken }) {
  const [holder,setHolder]=useState('');
  const [account,setAccount]=useState('');
  const [ifsc,setIfsc]=useState('');
  const [masked,setMasked]=useState('');
  const [error,setError]=useState('');
  const [message,setMessage]=useState('');
  useEffect(()=>{
    fetch(`${apiBase}/api/self-service/bank-details`,{credentials:'include'})
      .then(async r=>{const d=await r.json().catch(()=>({}));if(r.ok){setHolder(d.accountHolderName||'');setMasked(d.accountNumber||'');setIfsc(d.ifscCode||'');}else if(r.status!==404)throw new Error(d.message||'Could not load bank details.');})
      .catch(e=>setError(e.message));
  },[]);
  async function save(event){
    event.preventDefault();setError('');setMessage('');
    const r=await fetch(`${apiBase}/api/self-service/bank-details`,{method:'PUT',credentials:'include',
      headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrfToken},
      body:JSON.stringify({accountHolderName:holder,accountNumber:account,ifscCode:ifsc})});
    const d=await r.json().catch(()=>({}));
    if(!r.ok){setError(d.message||'Could not save bank details.');return;}
    setMessage(d.message||'Bank details saved securely.');setMasked('Account saved (masked)');setAccount('');
  }
  return <section className="import-panel"><p className="eyebrow">CONFIDENTIAL PAYROLL DATA</p><h2>My bank details</h2>
    {masked&&<p>Saved account: {masked} · IFSC: {ifsc}</p>}
    <form onSubmit={save}><label>Account holder name</label><input maxLength="160" required value={holder} onChange={e=>setHolder(e.target.value)}/>
      <label>Account number (6–20 digits)</label><input type="password" inputMode="numeric" autoComplete="off" minLength="6" maxLength="20" required value={account} onChange={e=>setAccount(e.target.value.replace(/\D/g,''))}/>
      <label>IFSC code</label><input maxLength="11" autoCapitalize="characters" required value={ifsc} onChange={e=>setIfsc(e.target.value.toUpperCase())}/>
      <button type="submit">Encrypt and save bank details</button></form>
    {error&&<p className="message error">{error}</p>}{message&&<p className="message success">{message}</p>}
    <small>Account number is encrypted on the server using AES-256-GCM. The encryption key must be backed up securely by the administrator.</small>
  </section>;
}


function ChangePassword({ csrfToken }) {
  const [currentPassword,setCurrentPassword]=useState('');
  const [newPassword,setNewPassword]=useState('');
  const [confirm,setConfirm]=useState('');
  const [error,setError]=useState('');
  const [message,setMessage]=useState('');
  async function submit(event){
    event.preventDefault();setError('');setMessage('');
    if(newPassword!==confirm){setError('New password and confirmation do not match.');return;}
    const r=await fetch(`${apiBase}/api/auth/change-password`,{method:'POST',credentials:'include',
      headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrfToken},
      body:JSON.stringify({currentPassword,newPassword})});
    const d=await r.json().catch(()=>({}));
    if(!r.ok){setError(d.message||d.errors?.join(', ')||'Password change failed.');return;}
    setCurrentPassword('');setNewPassword('');setConfirm('');setMessage(d.message||'Password changed.');
  }
  return <section className="import-panel"><p className="eyebrow">ACCOUNT SECURITY</p><h2>Change password</h2>
    <form onSubmit={submit}><label>Current password</label><input type="password" autoComplete="current-password" required value={currentPassword} onChange={e=>setCurrentPassword(e.target.value)}/>
      <label>New password (12+ characters)</label><input type="password" autoComplete="new-password" minLength="12" required value={newPassword} onChange={e=>setNewPassword(e.target.value)}/>
      <label>Confirm new password</label><input type="password" autoComplete="new-password" minLength="12" required value={confirm} onChange={e=>setConfirm(e.target.value)}/>
      <button type="submit">Change password</button></form>
    {error&&<p className="message error">{error}</p>}{message&&<p className="message success">{message}</p>}
  </section>;
}

function ModuleWorkspace({session,csrfToken}) {
  const [active,setActive]=useState('dashboard');
  useEffect(()=>{
    const handler=event=>setActive(event.detail);
    window.addEventListener('vemed-module-change',handler);
    return ()=>window.removeEventListener('vemed-module-change',handler);
  },[]);
  const roles=session.roles||[];
  const roleAccess = {
    employees: ['HR','Admin','SuperAdmin'],
    hr: ['HR','Management','Admin','SuperAdmin'],
    attendance: ['Employee','HR','Management','Admin','SuperAdmin'],
    shifts: ['HR','Admin','SuperAdmin'],
    leave: ['Employee'],
    'leave-approvals': ['Employee','HR','SuperAdmin'],
    payroll: ['Employee','HR','Management','Admin','SuperAdmin'],
    profile: ['Employee'],
    bank: ['Employee'],
    documents: ['Employee','HR','Management','Admin','SuperAdmin'],
    notifications: ['Employee','HR','Management','Admin','SuperAdmin'],
    users: ['Admin','SuperAdmin'],
    security: ['Employee','HR','Management','Admin','SuperAdmin']
  };
  if(active!=='dashboard' && roleAccess[active] && !roles.some(role=>roleAccess[active].includes(role)))
    return <section className="import-panel"><p className="eyebrow">ACCESS CONTROL</p><h2>Access denied</h2><p>Your account role does not have permission to open this module. Contact your administrator if access is required.</p></section>;
  if(active==='dashboard') return roles.includes('Employee')&&!roles.some(x=>['HR','Management','Admin','SuperAdmin'].includes(x)) ? <><EmployeeSelfService csrfToken={csrfToken}/><AttendanceEmployee/><PayrollWorkspace csrfToken={csrfToken} roles={roles}/></> : <><HrDashboard/><section className="modules">{[['Employee Master','Employee records and import'],['Attendance','Daily register and biometric punches'],['Leave Management','Employee and approval workflow'],['Monthly Payroll','Salary, attendance review and approvals'],['Reports','HR and payroll insights'],['eSSL Integration','Biometric device connection']].map(([title,desc])=><article key={title}><h2>{title}</h2><p>{desc}</p></article>)}</section></>;
  if(active==='employees') return <><EmployeeImport csrfToken={csrfToken}/><ReportingManagerAssignment csrfToken={csrfToken}/></>;
  if(active==='hr') return <HrDashboard/>;
  if(active==='attendance') return roles.includes('Employee')&&!roles.some(x=>['HR','Management','Admin','SuperAdmin'].includes(x))?<AttendanceEmployee/>:<AttendanceAdmin csrfToken={csrfToken}/>;
  if(active==='shifts') return <ShiftManagement csrfToken={csrfToken}/>;
  if(active==='payroll') return <PayrollWorkspace csrfToken={csrfToken} roles={roles}/>;
  if(active==='leave') return <EmployeeLeave csrfToken={csrfToken}/>;
  if(active==='leave-approvals') return <LeaveApprovals csrfToken={csrfToken}/>;
  if(active==='profile') return <><EmployeeSelfService csrfToken={csrfToken}/><EmployeeFamily csrfToken={csrfToken}/></>;
  if(active==='bank') return <EmployeeBankDetails csrfToken={csrfToken}/>;
  if(active==='documents') return <EmployeeDocuments csrfToken={csrfToken} roles={roles}/>;
  if(active==='notifications') return <NotificationInbox csrfToken={csrfToken}/>;
  if(active==='users') return <AdminUsers csrfToken={csrfToken}/>;
  if(active==='security') return <ChangePassword csrfToken={csrfToken}/>;
  return null;
}

function App() {
  const [activeModule, setActiveModule] = useState('dashboard');
  const [canReviewLeaves, setCanReviewLeaves] = useState(false);
  function openModule(module) { setActiveModule(module); window.dispatchEvent(new CustomEvent('vemed-module-change', { detail: module })); }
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
  useEffect(() => {
    let alive = true;
    setCanReviewLeaves(false);
    if (!session) return () => { alive = false; };
    if ((session.roles || []).some(role => ['HR','SuperAdmin'].includes(role))) {
      setCanReviewLeaves(true);
      return () => { alive = false; };
    }
    if ((session.roles || []).includes('Employee')) {
      fetch(`${apiBase}/api/leave`, { credentials: 'include' })
        .then(response => { if (alive) setCanReviewLeaves(response.ok); })
        .catch(() => { if (alive) setCanReviewLeaves(false); });
    }
    return () => { alive = false; };
  }, [session]);

  async function logout() {
    const response = await fetch(`${apiBase}/api/auth/logout`, {
      method: 'POST', credentials: 'include', headers: { 'X-CSRF-TOKEN': csrfToken }
    });
    if (response.ok) { setSession(null); setCsrfToken(''); }
    else setSessionError('Logout failed. Please retry.');
  }

  if (checking) return <main className="shell"><header><div className="brand"><img src="/vemed-logo.svg" alt="Vemed Pharmaceuticals logo" /></div></header><p>Checking secure session…</p></main>;

  return <main className="shell">
    <header><div className="brand"><img src="/vemed-logo.svg" alt="Vemed Pharmaceuticals logo" /></div><div className="subtitle">GIDC Estate Saykha, Bharuch, Gujarat · Human Resources · Attendance · Payroll</div></header>
    {session ? <>
      <div className="app-layout">
        <aside className="app-sidebar">
          <div className="sidebar-intro"><span className="sidebar-kicker">WORKSPACE</span><strong>Vemed ERP</strong><small>People & Payroll Suite</small></div>
          <div className="sidebar-group"><span className="sidebar-label">OVERVIEW</span>
            <button className={activeModule === 'dashboard' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('dashboard')}><span className="nav-icon">⌂</span>Dashboard</button>
          </div>
          <div className="sidebar-group"><span className="sidebar-label">PEOPLE OPERATIONS</span>
            {session.roles?.some(role => ['HR','Admin','SuperAdmin'].includes(role)) && <button className={activeModule === 'employees' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('employees')}><span className="nav-icon">♙</span>Employee Master</button>}
            {session.roles?.some(role => ['HR','Management','Admin','SuperAdmin'].includes(role)) && <button className={activeModule === 'hr' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('hr')}><span className="nav-icon">▦</span>HR Dashboard</button>}
            {session.roles?.some(role => ['Employee','HR','Management','Admin','SuperAdmin'].includes(role)) && <button className={activeModule === 'attendance' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('attendance')}><span className="nav-icon">◷</span>Attendance</button>}
            {session.roles?.some(role => ['HR','Admin','SuperAdmin'].includes(role)) && <button className={activeModule === 'shifts' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('shifts')}><span className="nav-icon">⇄</span>Shift Management</button>}
            {session.roles?.includes('Employee') && <button className={activeModule === 'leave' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('leave')}><span className="nav-icon">▤</span>My Leave</button>}
            {canReviewLeaves && <button className={activeModule === 'leave-approvals' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('leave-approvals')}><span className="nav-icon">✓</span>Leave Approvals</button>}
          </div>
          <div className="sidebar-group"><span className="sidebar-label">PAY & SELF SERVICE</span>
            <button className={activeModule === 'payroll' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('payroll')}><span className="nav-icon">₹</span>Monthly Payroll</button>
            {session.roles?.includes('Employee') && <button className={activeModule === 'profile' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('profile')}><span className="nav-icon">◎</span>My Profile</button>}
            {session.roles?.includes('Employee') && <button className={activeModule === 'bank' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('bank')}><span className="nav-icon">▣</span>Bank Details</button>}
            <button className={activeModule === 'documents' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('documents')}><span className="nav-icon">▧</span>Documents</button>
            <button className={activeModule === 'notifications' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('notifications')}><span className="nav-icon">♧</span>Notifications</button>
          </div>
          <div className="sidebar-group"><span className="sidebar-label">ADMINISTRATION</span>
            {session.roles?.some(x => ['Admin','SuperAdmin'].includes(x)) && <button className={activeModule === 'users' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('users')}><span className="nav-icon">⚙</span>User Management</button>}
            <button className={activeModule === 'security' ? 'nav-item active' : 'nav-item'} onClick={() => openModule('security')}><span className="nav-icon">⌑</span>Account Security</button>
          </div>
          <div className="sidebar-bottom"><span className="online-dot"></span> Secure company workspace <small>Vemed Pharmaceuticals</small></div>
        </aside>
        <section className="workspace-main">
          <div className="topbar">
            <div><span className="topbar-overline">VEMED PHARMACEUTICALS</span><strong>{activeModule === 'dashboard' ? 'Business overview' : activeModule.replaceAll('-', ' ').replace(/\b\w/g, c => c.toUpperCase())}</strong></div>
            <div className="topbar-user"><span className="avatar">{(session.user?.email || 'V').slice(0,1).toUpperCase()}</span><span><strong>{session.user?.email}</strong><small>{(session.roles || []).join(' · ')}</small></span><button type="button" className="signout-button" onClick={logout}>Sign out</button></div>
          </div>
          <section className="hero hero-compact"><div><p className="eyebrow">SECURE ERP SESSION</p><h1>Welcome back</h1><p>One workspace for people operations, attendance and monthly payroll.</p></div><span className="hero-mark">V</span></section>
          <ModuleWorkspace session={session} csrfToken={csrfToken} />
        </section>
      </div>
    </> : <><Login onLogin={(data, token) => { setSession(data); setCsrfToken(token); setSessionError(''); }} />
      {sessionError && <p className="message error" role="alert">{sessionError}</p>}<FirstAdminSetup /></>}
    <footer><span>© Vemed Pharmaceuticals · Vemed ERP</span><span>Plot No. C-217/218, GIDC Estate Saykha, Bharuch-392140, Gujarat, India</span><span><a href="mailto:info@vemedpharmaceuticals.com">info@vemedpharmaceuticals.com</a> · +91 99789 99086 · +91 98982 37848</span><span><a href="https://www.vemedpharmaceuticals.com/" target="_blank" rel="noreferrer">Company website</a></span></footer>
  </main>;
}

createRoot(document.getElementById('root')).render(<App />);

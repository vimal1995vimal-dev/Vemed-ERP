import React, { useState } from 'react';
import { createRoot } from 'react-dom/client';
import './style.css';

function EmployeeImport() {
  const [file, setFile] = useState(null);
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');
  const apiBase = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '');

  async function upload(event) {
    event.preventDefault();
    if (!file) return;
    setBusy(true); setResult(null); setError('');
    const body = new FormData();
    body.append('file', file);
    try {
      const response = await fetch(`${apiBase}/api/employees/import/xlsx`, {
        method: 'POST', body, credentials: 'include'
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message || (response.status === 401 || response.status === 403
        ? 'HR/Admin login is required to import employee records.' : 'Import failed. Check the file and API logs.'));
      setResult(data);
    } catch (e) { setError(e.message || 'Unable to connect to Vemed ERP API.'); }
    finally { setBusy(false); }
  }

  return (
    <section className="import-panel">
      <div>
        <p className="eyebrow">EMPLOYEE MASTER</p>
        <h2>Import attendance register</h2>
        <p>Upload the Excel register to create or update employee records. Only HR/Admin can import.</p>
        <small>Required columns: E.CODE and NAME. Also reads DATE OF JOINIG, DEPARTMENT and DESIGNATION. XLSX only, max 5 MB.</small>
      </div>
      <form onSubmit={upload}>
        <label htmlFor="employee-file">Excel workbook (.xlsx)</label>
        <input id="employee-file" type="file" accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
          onChange={e => { setFile(e.target.files?.[0] || null); setResult(null); setError(''); }} />
        <button type="submit" disabled={!file || busy}>{busy ? 'Importing…' : 'Import employee details'}</button>
      </form>
      {error && <p className="message error" role="alert">{error}</p>}
      {result && <div className="message success" role="status">
        <strong>Import processed</strong>
        <p>Created: {result.created} · Updated: {result.updated} · Skipped: {result.skipped}</p>
        {result.errors?.length > 0 && <ul>{result.errors.map((item, index) => <li key={index}>{item}</li>)}</ul>}
      </div>}
    </section>
  );
}

function App() {
  return (
    <main className="shell">
      <header>
        <div className="brand">VEMED <span>ERP</span></div>
        <div className="subtitle">Human Resources · Attendance · Payroll</div>
      </header>
      <section className="hero">
        <p className="eyebrow">ERP PLATFORM</p>
        <h1>Welcome to Vemed ERP</h1>
        <p>Unified foundation for employee management, attendance, leave and monthly payroll.</p>
        <div className="status"><i /> API integration foundation</div>
      </section>
      <EmployeeImport />
      <section className="modules">
        {[
          ['01', 'Employee Master', 'Employee records and self-service'],
          ['02', 'Attendance', 'Manual and biometric attendance'],
          ['03', 'Leave Management', 'Employee → Manager → HR'],
          ['04', 'Monthly Payroll', 'HR review → Management approval'],
          ['05', 'Reports', 'Dashboards and payroll reports'],
          ['06', 'eSSL Integration', 'Device gateway integration planned']
        ].map(([n, title, desc]) => (
          <article key={n}><small>{n}</small><h2>{title}</h2><p>{desc}</p></article>
        ))}
      </section>
      <footer>Vemed ERP · Development foundation · Not production ready</footer>
    </main>
  );
}

createRoot(document.getElementById('root')).render(<App />);

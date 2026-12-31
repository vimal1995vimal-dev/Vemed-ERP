import React from 'react';
import { createRoot } from 'react-dom/client';
import './style.css';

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

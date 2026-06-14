import { useState } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { useTheme } from '../context/ThemeContext';

const nav = [
  { to: '/', label: 'داشبورد', icon: '📊', end: true },
  { to: '/items', label: 'کالاها', icon: '📦' },
  { to: '/inventory', label: 'موجودی', icon: '🏷️' },
  { to: '/assets', label: 'دارایی‌ها', icon: '💻' },
  { to: '/approvals', label: 'تأییدها', icon: '✅' },
];

export default function Layout() {
  const { user, logout } = useAuth();
  const { theme, toggle } = useTheme();
  const [open, setOpen] = useState(false);

  return (
    <div className="app-shell">
      <aside className={`sidebar ${open ? '' : 'closed'}`}>
        <div className="brand">سامانه انبار و دارایی</div>
        {nav.map((n) => (
          <NavLink
            key={n.to}
            to={n.to}
            end={n.end}
            className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}
            onClick={() => setOpen(false)}
          >
            <span>{n.icon}</span>
            <span>{n.label}</span>
          </NavLink>
        ))}
      </aside>

      <div className="main">
        <header className="topbar">
          <div className="row">
            <button className="icon-btn menu-toggle" onClick={() => setOpen((o) => !o)}>☰</button>
            <strong>{user?.fullName}</strong>
            <span className="muted">{user?.roles.join('، ')}</span>
          </div>
          <div className="row">
            <button className="icon-btn" onClick={toggle} title="تغییر حالت روشن/تاریک">
              {theme === 'light' ? '🌙' : '☀️'}
            </button>
            <button className="btn sm secondary" onClick={logout}>خروج</button>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

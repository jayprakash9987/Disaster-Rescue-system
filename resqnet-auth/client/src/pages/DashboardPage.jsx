import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export default function DashboardPage() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [logoutError, setLogoutError] = useState('');
  const label = user.role[0].toUpperCase() + user.role.slice(1);
  const cards = user.role === 'candidate'
    ? [['Resume intelligence', 'Upload a resume to begin your analysis.'], ['Matched roles', 'Your personalized job matches will appear here.'], ['Applications', 'Track every opportunity in one place.']]
    : user.role === 'recruiter'
      ? [['Open roles', 'Create your first role to start matching candidates.'], ['Candidate pipeline', 'Review AI-assisted candidate scores.'], ['Team activity', 'Keep your hiring workflow moving.']]
      : [['User management', 'Review candidate and recruiter accounts.'], ['Platform health', 'Monitor authentication and platform activity.'], ['Governance', 'Admin accounts are controlled securely.']];
  const signOut = async () => {
    setLogoutError('');
    try {
      await logout();
    } catch {
      setLogoutError('Your browser session ended, but the server could not confirm revocation. Check your connection and try again.');
    } finally {
      navigate('/login', { replace: true });
    }
  };

  return <main className="dashboard">
    <header className="dashboard-nav">
      <div className="brand"><span className="brand-mark">R</span><strong>RESQNET</strong></div>
      <div className="user-menu"><span className="user-avatar">{user.fullName[0]}</span><span>{user.fullName}<small>{label}</small></span><button onClick={signOut}>Log out</button></div>
    </header>
    <section className="dashboard-content">
      <span className="eyebrow">{label.toUpperCase()} WORKSPACE</span>
      <h1>Good to see you, {user.fullName.split(' ')[0]}.</h1>
      <p className="subtitle">Your intelligent career workspace is ready when you are.</p>
      {logoutError && <div className="form-error" role="alert">{logoutError}</div>}
      <div className="dashboard-grid">{cards.map(([title, text]) => <article className="dashboard-card" key={title}><span className="card-icon">✦</span><h2>{title}</h2><p>{text}</p><button className="text-button">Explore workspace →</button></article>)}</div>
    </section>
  </main>;
}

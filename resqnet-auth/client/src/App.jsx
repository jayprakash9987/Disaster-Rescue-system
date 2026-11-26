import { Navigate, Route, Routes } from 'react-router-dom';
import LoginPage from './pages/LoginPage';
import SignupPage from './pages/SignupPage';
import ForgotPasswordPage from './pages/ForgotPasswordPage';
import ResetPasswordPage from './pages/ResetPasswordPage';
import DashboardPage from './pages/DashboardPage';
import ProtectedRoute from './components/ProtectedRoute';
import { useAuth } from './context/AuthContext';
import { dashboardPath } from './utils/routes';

export default function App() {
  const { user, loading } = useAuth();
  const dashboard = loading ? <div className="screen-center">Loading your workspace…</div> : <Navigate to={user ? dashboardPath(user.role) : '/login'} replace />;

  return <Routes>
    <Route path="/" element={<Navigate to="/dashboard" replace />} />
    <Route path="/dashboard" element={dashboard} />
    <Route path="/login" element={<LoginPage />} />
    <Route path="/signup" element={<SignupPage />} />
    <Route path="/forgot-password" element={<ForgotPasswordPage />} />
    <Route path="/reset-password" element={<ResetPasswordPage />} />
    <Route element={<ProtectedRoute roles={['candidate']} />}><Route path="/candidate/dashboard" element={<DashboardPage />} /></Route>
    <Route element={<ProtectedRoute roles={['recruiter']} />}><Route path="/recruiter/dashboard" element={<DashboardPage />} /></Route>
    <Route element={<ProtectedRoute roles={['admin']} />}><Route path="/admin/dashboard" element={<DashboardPage />} /></Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes>;
}

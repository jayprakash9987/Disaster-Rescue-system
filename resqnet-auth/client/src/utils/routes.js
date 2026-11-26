export function dashboardPath(role) {
  if (role === 'candidate') return '/candidate/dashboard';
  if (role === 'recruiter') return '/recruiter/dashboard';
  if (role === 'admin') return '/admin/dashboard';
  return '/login';
}

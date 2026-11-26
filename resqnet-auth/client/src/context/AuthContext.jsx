import { createContext, useContext, useEffect, useState } from 'react';
import { api, setAccessToken } from '../api';

const AuthContext = createContext(null);
export function AuthProvider({ children }) {
  const [user, setUser] = useState(null); const [loading, setLoading] = useState(true);
  useEffect(() => {
    const expireSession = () => { setAccessToken(null); setUser(null); };
    window.addEventListener('auth:expired', expireSession);
    api.post('/auth/refresh').then(({ data }) => { setAccessToken(data.accessToken); setUser(data.user); }).catch(() => {}).finally(() => setLoading(false));
    return () => window.removeEventListener('auth:expired', expireSession);
  }, []);
  const login = async payload => { const { data } = await api.post('/auth/login', payload); setAccessToken(data.accessToken); setUser(data.user); return data.user; };
  const register = async payload => { const { data } = await api.post('/auth/register', payload); setAccessToken(data.accessToken); setUser(data.user); return data.user; };
  const googleLogin = async payload => { const { data } = await api.post('/auth/google', payload); setAccessToken(data.accessToken); setUser(data.user); return data.user; };
  const logout = async () => {
    try {
      await api.post('/auth/logout');
    } finally {
      setAccessToken(null);
      setUser(null);
    }
  };
  return <AuthContext.Provider value={{ user, loading, login, register, googleLogin, logout }}>{children}</AuthContext.Provider>;
}
export const useAuth = () => useContext(AuthContext);

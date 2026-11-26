import axios from 'axios';

export const api = axios.create({ baseURL: import.meta.env.VITE_API_URL || 'http://localhost:5000/api', withCredentials: true });
let accessToken = null;
export const setAccessToken = token => { accessToken = token; };
api.interceptors.request.use(config => { if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`; return config; });
let refreshing;
api.interceptors.response.use(response => response, async error => {
  const original = error.config;
  const isPublicAuthRequest = /\/auth\/(login|register|google|forgot-password|reset-password|logout)(\?|$)/.test(original?.url || '');
  if (error.response?.status === 401 && !original?._retry && !isPublicAuthRequest && !original?.url?.includes('/auth/refresh')) {
    original._retry = true;
    refreshing ||= api.post('/auth/refresh').finally(() => { refreshing = null; });
    try {
      const response = await refreshing;
      setAccessToken(response.data.accessToken);
      original.headers.Authorization = `Bearer ${response.data.accessToken}`;
      return api(original);
    } catch (refreshError) {
      setAccessToken(null);
      window.dispatchEvent(new Event('auth:expired'));
      return Promise.reject(refreshError);
    }
  }
  return Promise.reject(error);
});

import { GoogleLogin } from '@react-oauth/google';

export default function GoogleButton({ onSuccess, onError }) {
  if (!import.meta.env.VITE_GOOGLE_CLIENT_ID) {
    return <p className="google-unavailable" role="status">Google sign-in is unavailable until it is configured.</p>;
  }
  return <div className="google-button"><GoogleLogin onSuccess={onSuccess} onError={onError} useOneTap={false} theme="outline" size="large" width="360" text="continue_with" /></div>;
}

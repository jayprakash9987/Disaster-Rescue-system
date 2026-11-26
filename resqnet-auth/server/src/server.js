import 'dotenv/config';
import express from 'express';
import mongoose from 'mongoose';
import cors from 'cors';
import helmet from 'helmet';
import cookieParser from 'cookie-parser';
import authRoutes from './routes/auth.routes.js';
import { errorHandler, notFound } from './middleware/error.js';

const required = ['MONGODB_URI', 'JWT_ACCESS_SECRET', 'JWT_REFRESH_SECRET', 'FRONTEND_ORIGIN', 'PASSWORD_RESET_URL'];
const missing = required.filter(name => !process.env[name]);
if (missing.length) throw new Error(`Missing required environment variables: ${missing.join(', ')}`);
if (process.env.NODE_ENV === 'production' && !process.env.GOOGLE_CLIENT_ID) {
  throw new Error('GOOGLE_CLIENT_ID is required in production.');
}
for (const name of ['JWT_ACCESS_SECRET', 'JWT_REFRESH_SECRET']) {
  if (process.env[name].length < 32) throw new Error(`${name} must be at least 32 characters long.`);
}
try {
  new URL(process.env.PASSWORD_RESET_URL);
} catch {
  throw new Error('PASSWORD_RESET_URL must be an absolute URL.');
}
if (process.env.NODE_ENV === 'production' && process.env.COOKIE_SECURE === 'false') {
  console.warn('Ignoring COOKIE_SECURE=false in production; refresh cookies will always be Secure.');
}
if (process.env.NODE_ENV === 'production') {
  const missingMailConfig = ['SMTP_HOST', 'SMTP_USER', 'SMTP_PASSWORD', 'MAIL_FROM'].filter(name => !process.env[name]);
  if (missingMailConfig.length) throw new Error(`Missing production email configuration: ${missingMailConfig.join(', ')}`);
  if (new URL(process.env.FRONTEND_ORIGIN).protocol !== 'https:' || new URL(process.env.PASSWORD_RESET_URL).protocol !== 'https:') {
    throw new Error('Production FRONTEND_ORIGIN and PASSWORD_RESET_URL must use HTTPS.');
  }
}
const app = express();
const proxyHops = Number(process.env.TRUST_PROXY_HOPS || 0);
if (!Number.isInteger(proxyHops) || proxyHops < 0) throw new Error('TRUST_PROXY_HOPS must be a non-negative integer.');
app.set('trust proxy', proxyHops);
app.use(helmet());
app.use(cors({ origin: process.env.FRONTEND_ORIGIN || 'http://localhost:5173', credentials: true }));
app.use(express.json({ limit: '100kb' }));
app.use(cookieParser());
app.get('/health', (req, res) => res.json({ status: 'ok' }));
app.use('/api/auth', authRoutes);
app.use(notFound);
app.use(errorHandler);

const port = Number(process.env.PORT || 5000);
async function start() { await mongoose.connect(process.env.MONGODB_URI); app.listen(port, () => console.log(`RESQNET auth API listening on port ${port}`)); }
start().catch(error => { console.error('Unable to start authentication API:', error); process.exit(1); });

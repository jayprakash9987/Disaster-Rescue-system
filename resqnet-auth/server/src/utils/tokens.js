import crypto from 'node:crypto';
import jwt from 'jsonwebtoken';

const accessSecret = () => {
  if (!process.env.JWT_ACCESS_SECRET) throw new Error('JWT_ACCESS_SECRET is not configured');
  return process.env.JWT_ACCESS_SECRET;
};
const refreshSecret = () => {
  if (!process.env.JWT_REFRESH_SECRET) throw new Error('JWT_REFRESH_SECRET is not configured');
  return process.env.JWT_REFRESH_SECRET;
};

export const createAccessToken = user => jwt.sign({ sub: user.id, role: user.role }, accessSecret(), { expiresIn: '15m' });
export const createRefreshToken = (user, rememberMe) => jwt.sign(
  { sub: user.id, type: 'refresh', jti: crypto.randomUUID() },
  refreshSecret(),
  { expiresIn: rememberMe ? '30d' : '7d' }
);
export const verifyRefreshToken = token => {
  const payload = jwt.verify(token, refreshSecret());
  if (typeof payload === 'string' || payload.type !== 'refresh' || !payload.sub) {
    throw new Error('Invalid refresh token');
  }
  return payload;
};
export const randomToken = () => crypto.randomBytes(32).toString('hex');
export const hashToken = token => crypto.createHash('sha256').update(token).digest('hex');

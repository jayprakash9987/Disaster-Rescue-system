import bcrypt from 'bcryptjs';
import { OAuth2Client } from 'google-auth-library';
import User from '../models/User.js';
import Session from '../models/Session.js';
import PasswordResetToken from '../models/PasswordResetToken.js';
import { createAccessToken, createRefreshToken, hashToken, randomToken, verifyRefreshToken } from '../utils/tokens.js';
import { sendPasswordResetEmail } from '../services/mailer.js';

const googleClient = new OAuth2Client(process.env.GOOGLE_CLIENT_ID);
const cookieOptions = () => ({ httpOnly: true, secure: process.env.NODE_ENV === 'production' || process.env.COOKIE_SECURE === 'true', sameSite: 'lax', path: '/api/auth' });
const publicUser = user => ({ id: user.id, fullName: user.fullName, email: user.email, role: user.role, profileImage: user.profileImage, isVerified: user.isVerified });
async function issueSession(user, res, rememberMe = false) {
  const lifetime = (rememberMe ? 30 : 7) * 86400000;
  const refreshToken = createRefreshToken(user, rememberMe);
  await Session.create({
    userId: user.id,
    tokenHash: hashToken(refreshToken),
    rememberMe,
    expiresAt: new Date(Date.now() + lifetime)
  });
  res.cookie('refreshToken', refreshToken, {
    ...cookieOptions(),
    ...(rememberMe ? { maxAge: lifetime } : {})
  });
  return createAccessToken(user);
}

export async function register(req, res, next) {
  try {
    const { fullName, email, password, role } = req.body;
    if (await User.exists({ email })) return res.status(409).json({ message: 'An account with that email already exists.' });
    const user = await User.create({ fullName, email, role, passwordHash: await bcrypt.hash(password, 12), authProvider: 'local', termsAcceptedAt: new Date(), isVerified: false });
    const accessToken = await issueSession(user, res);
    res.status(201).json({ accessToken, user: publicUser(user) });
  } catch (error) { next(error); }
}

export async function login(req, res, next) {
  try {
    const user = await User.findOne({ email: req.body.email }).select('+passwordHash');
    if (!user || !user.passwordHash || !(await bcrypt.compare(req.body.password, user.passwordHash))) return res.status(401).json({ message: 'Invalid email or password.' });
    if (!user.isActive) return res.status(403).json({ message: 'This account has been suspended.' });
    const accessToken = await issueSession(user, res, req.body.rememberMe === true);
    res.json({ accessToken, user: publicUser(user) });
  } catch (error) { next(error); }
}

export async function googleLogin(req, res, next) {
  try {
    const { credential, role, termsAccepted } = req.body;
    if (!process.env.GOOGLE_CLIENT_ID) {
      return res.status(503).json({ message: 'Google sign-in is not configured on this server.' });
    }
    let ticket;
    try {
      ticket = await googleClient.verifyIdToken({ idToken: credential, audience: process.env.GOOGLE_CLIENT_ID });
    } catch (error) {
      if (error.response?.status >= 500) return next(error);
      return res.status(401).json({ message: 'Google credential is invalid or expired.' });
    }
    const payload = ticket.getPayload();
    if (!payload?.email || !payload.email_verified) return res.status(401).json({ message: 'Google account email is not verified.' });
    let user = await User.findOne({ $or: [{ googleId: payload.sub }, { email: payload.email.toLowerCase() }] }).select('+passwordHash');
    if (!user) {
      if (!['candidate', 'recruiter'].includes(role)) {
        return res.status(409).json({ code: 'ROLE_REQUIRED', message: 'Select Candidate or Recruiter to continue.' });
      }
      if (termsAccepted !== true && termsAccepted !== 'true') {
        return res.status(400).json({ code: 'TERMS_REQUIRED', message: 'Accept the Terms of Service and Privacy Policy to create an account.' });
      }
      user = await User.create({ fullName: payload.name || payload.email.split('@')[0], email: payload.email.toLowerCase(), googleId: payload.sub, role, profileImage: payload.picture, authProvider: 'google', termsAcceptedAt: new Date(), isVerified: true });
    } else {
      if (user.googleId && user.googleId !== payload.sub) return res.status(409).json({ message: 'This email is linked to another Google account.' });
      if (!user.googleId) { user.googleId = payload.sub; user.profileImage ||= payload.picture; user.authProvider = user.passwordHash ? 'hybrid' : 'google'; await user.save(); }
    }
    if (!user.isActive) return res.status(403).json({ message: 'This account has been suspended.' });
    const accessToken = await issueSession(user, res);
    res.json({ accessToken, user: publicUser(user) });
  } catch (error) { next(error); }
}

export async function refresh(req, res, next) {
  const token = req.cookies.refreshToken;
  if (!token) return res.status(401).json({ message: 'Refresh session not found.' });

  let payload;
  try {
    payload = verifyRefreshToken(token);
  } catch {
    res.clearCookie('refreshToken', cookieOptions());
    return res.status(401).json({ message: 'Refresh session expired.' });
  }

  try {
    const session = await Session.findOneAndDelete({
      userId: payload.sub,
      tokenHash: hashToken(token),
      expiresAt: { $gt: new Date() }
    });
    const user = session ? await User.findById(payload.sub) : null;
    if (!session || !user?.isActive) {
      res.clearCookie('refreshToken', cookieOptions());
      return res.status(401).json({ message: 'Refresh session expired.' });
    }
    const accessToken = await issueSession(user, res, session.rememberMe);
    return res.json({ accessToken, user: publicUser(user) });
  } catch (error) {
    return next(error);
  }
}

export async function logout(req, res, next) {
  try { const token = req.cookies.refreshToken; if (token) await Session.deleteOne({ tokenHash: hashToken(token) }); res.clearCookie('refreshToken', cookieOptions()); res.status(204).end(); } catch (error) { next(error); }
}

export async function forgotPassword(req, res) {
  const generic = { message: 'If an account exists for that email, a reset link has been sent.' };
  res.status(202).json(generic);

  void (async () => {
    const user = await User.findOne({ email: req.body.email });
    if (user) {
      const raw = randomToken();
      await PasswordResetToken.deleteMany({ userId: user.id });
      await PasswordResetToken.create({ userId: user.id, tokenHash: hashToken(raw), expiresAt: new Date(Date.now() + 30 * 60000) });
      const resetUrl = new URL(process.env.PASSWORD_RESET_URL);
      resetUrl.searchParams.set('token', raw);
      sendPasswordResetEmail(user.email, resetUrl.toString()).catch(error => {
        console.error('Unable to deliver password reset email:', error);
      });
    }
  })().catch(error => {
    console.error('Unable to process password reset request:', error);
  });
}

export async function resetPassword(req, res, next) {
  try {
    const record = await PasswordResetToken.findOneAndUpdate(
      { tokenHash: hashToken(req.body.token), usedAt: null, expiresAt: { $gt: new Date() } },
      { $set: { usedAt: new Date() } },
      { new: true }
    );
    if (!record) return res.status(400).json({ message: 'Reset token is invalid or expired.' });

    const user = await User.findById(record.userId).select('+passwordHash');
    if (!user) return res.status(400).json({ message: 'Reset token is invalid or expired.' });
    user.passwordHash = await bcrypt.hash(req.body.password, 12);
    user.authProvider = user.googleId ? 'hybrid' : 'local';
    await user.save();
    await Session.deleteMany({ userId: user.id });
    res.clearCookie('refreshToken', cookieOptions());
    res.json({ message: 'Password reset successfully. Please log in.' });
  } catch (error) { next(error); }
}

export async function me(req, res) { res.json({ user: publicUser(req.user) }); }

export async function listUsers(req, res, next) {
  try {
    const users = await User.find()
      .select('fullName email role profileImage isVerified isActive createdAt')
      .sort({ createdAt: -1 })
      .lean();
    res.json({ users });
  } catch (error) {
    next(error);
  }
}

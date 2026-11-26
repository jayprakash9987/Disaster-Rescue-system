import 'dotenv/config';
import bcrypt from 'bcryptjs';
import mongoose from 'mongoose';
import User from '../models/User.js';

const { MONGODB_URI, ADMIN_EMAIL, ADMIN_FULL_NAME, ADMIN_PASSWORD } = process.env;
if (!MONGODB_URI || !ADMIN_EMAIL || !ADMIN_FULL_NAME || !ADMIN_PASSWORD) {
  throw new Error('Set MONGODB_URI, ADMIN_EMAIL, ADMIN_FULL_NAME, and ADMIN_PASSWORD to provision an admin account.');
}
if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(ADMIN_EMAIL) || ADMIN_FULL_NAME.trim().length < 2) {
  throw new Error('Provide a valid admin email and a full name of at least two characters.');
}
if (ADMIN_PASSWORD.length < 8 || !/[a-z]/.test(ADMIN_PASSWORD) || !/[A-Z]/.test(ADMIN_PASSWORD) || !/[0-9]/.test(ADMIN_PASSWORD) || !/[^A-Za-z0-9]/.test(ADMIN_PASSWORD)) {
  throw new Error('ADMIN_PASSWORD must contain at least 8 characters, including uppercase, lowercase, a number, and a special character.');
}

try {
  await mongoose.connect(MONGODB_URI);
  const email = ADMIN_EMAIL.trim().toLowerCase();
  if (await User.exists({ email })) throw new Error('An account already exists for ADMIN_EMAIL.');
  await User.create({
    fullName: ADMIN_FULL_NAME.trim(),
    email,
    passwordHash: await bcrypt.hash(ADMIN_PASSWORD, 12),
    role: 'admin',
    authProvider: 'local'
  });
  console.log(`Created admin account: ${email}`);
} finally {
  await mongoose.disconnect();
}

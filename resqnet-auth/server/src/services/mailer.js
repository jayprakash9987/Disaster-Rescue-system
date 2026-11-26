import nodemailer from 'nodemailer';

export async function sendPasswordResetEmail(email, resetUrl) {
  const required = ['SMTP_HOST', 'SMTP_USER', 'SMTP_PASSWORD', 'MAIL_FROM'];
  const missing = required.filter(name => !process.env[name]);
  if (missing.length) throw new Error(`Password reset email is not configured. Missing: ${missing.join(', ')}`);
  const transporter = nodemailer.createTransport({ host: process.env.SMTP_HOST, port: Number(process.env.SMTP_PORT || 587), secure: Number(process.env.SMTP_PORT) === 465, auth: { user: process.env.SMTP_USER, pass: process.env.SMTP_PASSWORD } });
  await transporter.sendMail({ from: process.env.MAIL_FROM, to: email, subject: 'Reset your RESQNET password', text: `Reset your password using this link: ${resetUrl}` });
}

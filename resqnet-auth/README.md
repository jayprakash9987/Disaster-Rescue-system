# RESQNET Authentication System

Standalone React + Express + MongoDB authentication service. The existing ASP.NET application is not modified.

## Requirements
- Node.js 20+
- MongoDB 7+ locally or a MongoDB Atlas URI
- A Google Cloud OAuth Web application client ID
- SMTP credentials for password-reset email delivery

## Local setup
1. Copy `server/.env.example` to `server/.env`; configure MongoDB and generate the JWT secrets with `node -e "console.log(require('crypto').randomBytes(48).toString('base64url'))"` (run it twice for independent secrets). Google OAuth is disabled in development until a client ID is configured; it is required in production.
2. Copy `client/.env.example` to `client/.env` and set the same Google client ID as `VITE_GOOGLE_CLIENT_ID`.
3. In Google Cloud Console, configure the OAuth consent screen and create a **Web application** OAuth client. Add `http://localhost:5173` as an authorized JavaScript origin. Use the client ID in both environment files; this flow verifies Google ID tokens and does not need a client secret in the browser.
4. Start MongoDB locally or create a MongoDB Atlas database and use its connection string for `MONGODB_URI`. Allow the API host in the Atlas network access list.
5. In one terminal run `cd server`, `npm install`, `npm run dev`. In another run `cd client`, `npm install`, `npm run dev`.

The API uses short-lived access tokens kept only in memory and rotating refresh tokens in HttpOnly cookies. Refresh cookies are Secure automatically in production; deploy the API and frontend over HTTPS and configure `FRONTEND_ORIGIN` to the exact frontend origin. If running behind a trusted reverse proxy, set `TRUST_PROXY_HOPS` to the exact proxy hop count (the default is `0`). Set working SMTP values (`SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, and `MAIL_FROM`) to deliver password-reset links. Reset links use `PASSWORD_RESET_URL` and expire after 30 minutes.

Candidates and recruiters can self-register. Admins cannot be created through the public registration or Google endpoints. To provision one from a trusted operator environment, set `ADMIN_EMAIL`, `ADMIN_FULL_NAME`, and `ADMIN_PASSWORD` alongside `MONGODB_URI` in `server/.env`, then run `npm run create-admin` from `server`. The command hashes the password and refuses to overwrite an existing account.

Role workspaces are routed at `/candidate/dashboard`, `/recruiter/dashboard`, and `/admin/dashboard`. The API validates submitted roles and never accepts `admin` for self-registration. `GET /api/auth/admin/users` demonstrates server-enforced admin authorization; use the same `requireRole` middleware on other protected application APIs.

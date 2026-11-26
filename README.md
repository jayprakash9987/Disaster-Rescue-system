# RESQNET Disaster Rescue System

This repository contains two independent applications:

- **DisasterRescueSystem** — ASP.NET Core MVC incident coordination app using SQL Server, ASP.NET Identity, and SignalR.
- **resqnet-auth** — standalone React and Express authentication service using MongoDB. It has its own setup and is not connected to the ASP.NET application's identity database.

## DisasterRescueSystem

### Requirements

- .NET 10 SDK
- SQL Server LocalDB for the default development connection, or another SQL Server connection string

### Run locally

From the repository root:

```powershell
Set-Location .\DisasterRescueSystem
dotnet restore
dotnet run --launch-profile http
```

Open [http://localhost:5133](http://localhost:5133). The app applies EF Core migrations at startup. The default connection uses LocalDB and is configured in `appsettings.json`; override it with the `ConnectionStrings__DefaultConnection` environment variable when using another SQL Server.

Build the app with:

```powershell
dotnet build
```

### Accounts and roles

Public registrations are assigned the `RescueTeam` role. The app also uses `RescueAgency`, `EmergencyAuthority`, and `SuperAdmin` roles. Alert creation is available to signed-in users in these roles.

No default administrator password or sample alert/agency records are created. To provision an initial administrator on startup, set these environment variables before running the app:

```powershell
$env:InitialAdmin__Email = "admin@example.com"
$env:InitialAdmin__Password = "Use-a-strong-password"
```

The password is stored as an Identity hash in the database. Keep real credentials out of source control.

### Google sign-in

Google sign-in is enabled when both values are configured:

```powershell
$env:Authentication__Google__ClientId = "your-google-client-id"
$env:Authentication__Google__ClientSecret = "your-google-client-secret"
```

For the HTTP development profile, add `http://localhost:5133/signin-google` as an authorized redirect URI for the Google OAuth web client. Do not commit the client secret.

### Email verification codes

Password sign-in, Google sign-in, and new account registration all require a six-digit email code before a RESQNET session is created. Codes expire after five minutes, allow up to five attempts, and can be requested once per minute. Configure a real SMTP account before users try to authenticate:

```powershell
$env:Email__Smtp__Host = "smtp.example.com"
$env:Email__Smtp__Port = "587"
$env:Email__Smtp__Security = "StartTls"
$env:Email__Smtp__Username = "smtp-user"
$env:Email__Smtp__Password = "smtp-password"
$env:Email__Smtp__From = "no-reply@example.com"
```

`Email__Smtp__Security` accepts MailKit `SecureSocketOptions` values such as `StartTls` (the default), `SslOnConnect`, or `StartTlsWhenAvailable`. Omit username and password only when the SMTP server does not require authentication. If SMTP is missing or unavailable, sign-in fails closed and the application logs the delivery error; it never skips verification. Store SMTP credentials in environment variables or a secret manager, not in source control.

For multi-instance production deployments, persist and share ASP.NET Core Data Protection keys across instances so verification challenges remain readable for their five-minute lifetime.

Disaster alerts are persisted in SQL Server and published to connected clients through the `/hubs/rescue` SignalR hub.

## Standalone `resqnet-auth` service

Follow [resqnet-auth/README.md](./resqnet-auth/README.md) for its Node.js, MongoDB, Google OAuth, and SMTP configuration. The server tests can be run from `resqnet-auth/server` with `npm test`; build the React client from `resqnet-auth/client` with `npm run build`.

## Configuration and secrets

Local `.env` files, .NET build output, Node dependencies, and IDE state are ignored by Git. Start from the committed `.env.example` files where applicable, and provide real credentials through local environment variables or another secret manager.

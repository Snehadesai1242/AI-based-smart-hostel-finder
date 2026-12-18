HOSTELFINDER PRO - ASP.NET Core 8 MVC + SQL Server
RUN: open HostelFinderPro.sln in Visual Studio 2022 (.NET 8 SDK) -> F5. DB + demo data are created automatically.
Default DB = LocalDB. For SQL Server change ConnectionStrings:Default in appsettings.json.
Demo logins: admin@demo.com/Admin@123  owner@demo.com/Owner@123  user@demo.com/User@123  (change before going live)

INTEGRATIONS (all optional - app works without them; set via appsettings.json, User Secrets or env vars e.g. Anthropic__ApiKey):
 Anthropic:ApiKey / Model      -> real Claude AI recommendations (else smart rule-based fallback)
 Razorpay:KeyId / KeySecret    -> real payments (else DEMO payment mode, never use demo mode in production)
 Smtp:Host/Port/User/Pass/From -> email notifications (Gmail: smtp.gmail.com, 587, app password)
 Twilio:AccountSid/AuthToken/From -> SMS notifications
Without Smtp/Twilio, messages are only written to the console log.

SECURITY: PBKDF2 password hashing, account lockout, rate limiting, global CSRF protection, secure upload validation (type, size, file signature),
 over-posting protection, ownership checks, CSP + security headers, hardened cookies, server-side validation.
 NEVER commit real API keys. Use User Secrets (right-click project > Manage User Secrets).

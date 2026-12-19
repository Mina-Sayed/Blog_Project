# Backend secrets configuration

`BlogBack/Blog/appsettings.json` is committed with **empty placeholders only**. Never put real
credentials in any `appsettings*.json` file or anywhere else under version control.

Provide values through environment variables or the .NET Secret Manager (user-secrets).

## Configuration keys

| Configuration key | Environment variable | Notes |
| --- | --- | --- |
| `Jwt:Key` | `Jwt__Key` | JWT signing key. Use a random value of at least 256 bits (32 bytes). The app refuses to start with a missing or shorter key. |
| `Jwt:Issuer` | `Jwt__Issuer` | Defaults to `BlogApi` in `appsettings.json`. |
| `Jwt:Audience` | `Jwt__Audience` | Defaults to `BlogUser` in `appsettings.json`. |
| `Jwt:ExpireDays` | `Jwt__ExpireDays` | Access-token lifetime in days. Defaults to `1`; the SPA refreshes silently via refresh tokens. |
| `Jwt:RefreshTokenExpireDays` | `Jwt__RefreshTokenExpireDays` | Refresh-token lifetime in days. Defaults to `30`; tokens rotate on every use. |
| `DataProtection:KeyPath` | `DataProtection__KeyPath` | Optional directory for a persistent ASP.NET DataProtection key ring. Only needed when more than one instance must decrypt Identity tokens (e.g. password-reset links). On a single instance the ephemeral default is fine. |
| `EmailSettings:Server` | `EmailSettings__Server` | SMTP host. Defaults to `smtp.gmail.com` in `appsettings.json`. |
| `EmailSettings:Port` | `EmailSettings__Port` | SMTP port (STARTTLS). Defaults to `587`; use `2525` where the host blocks 587 (e.g. Render free). |
| `EmailSettings:Username` | `EmailSettings__Username` | Optional SMTP login. Leave empty when the provider authenticates with the sender address itself (Gmail). Relay providers (Brevo, Resend, Mailjet) issue a separate SMTP username — set it here. |
| `EmailSettings:Password` | `EmailSettings__Password` | SMTP password, app-specific password, or provider SMTP key. |
| `EmailSettings:SenderEmail` | `EmailSettings__SenderEmail` | From address. Must be a verified sender with relay providers; also the SMTP login when `Username` is empty. |
| `EmailSettings:SenderName` | `EmailSettings__SenderName` | Display name on outgoing mail. Defaults to `Blog App`. |
| `ConnectionStrings:Connection1` | `ConnectionStrings__Connection1` | PostgreSQL connection string, for example `Host=localhost;Port=5432;Database=blog;Username=blog;Password=...`. |
| `Seed:DefaultPassword` | `Seed__DefaultPassword` | Password for the development seed users. If empty, seeding users is skipped. Must satisfy the password policy (at least 12 characters with a digit, an uppercase and a lowercase letter). |
| `Frontend:Origin` | `Frontend__Origin` | Allowed CORS origin. Also used as the base URL for reset-password and email-confirmation links. Defaults to `http://localhost:5173`; set this in non-development environments. |
| `Auth:RequireEmailConfirmation` | `Auth__RequireEmailConfirmation` | Defaults to `false`. Registration always sends a confirmation email; set to `true` (once SMTP works) to block sign-in until the email is confirmed. Seeded users are created confirmed, so enabling it never locks them out. |
| `ForwardedHeaders:Enabled` | `ForwardedHeaders__Enabled` | Set to `true` behind a reverse proxy / PaaS load balancer that terminates TLS, so real client IP and scheme are honored. |

Environment variables take precedence over JSON files, so production deployments should set the
`__`-separated names above in the host's secret store or environment.

## User-secrets (local development)

User-secrets are loaded only when `ASPNETCORE_ENVIRONMENT=Development`. Initialize once per
checkout (this adds a `UserSecretsId` to `Blog.csproj`; it is not a secret):

```bash
dotnet user-secrets init --project BlogBack/Blog/Blog.csproj
```

Then set the values:

```bash
dotnet user-secrets set "Jwt:Key" "<random-256-bit-key>" --project BlogBack/Blog/Blog.csproj
# Optional overrides (defaults shown):
dotnet user-secrets set "Jwt:ExpireDays" "1" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "Jwt:RefreshTokenExpireDays" "30" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "Jwt:Issuer" "BlogApi" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "Jwt:Audience" "BlogUser" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "EmailSettings:SenderEmail" "<smtp-account>" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "EmailSettings:Password" "<smtp-password>" --project BlogBack/Blog/Blog.csproj
# Only for relay providers whose SMTP login differs from the sender address:
dotnet user-secrets set "EmailSettings:Username" "<smtp-username>" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "ConnectionStrings:Connection1" "<connection-string>" --project BlogBack/Blog/Blog.csproj
dotnet user-secrets set "Seed:DefaultPassword" "<development-seed-password>" --project BlogBack/Blog/Blog.csproj
```

Values are stored outside the repository (under the user profile) and are never committed.

## Free provider example (Brevo)

Brevo's free plan sends 300 emails/day over SMTP, which covers confirmation and
password-reset mail for a small blog. In the Brevo dashboard, verify a sender address,
then create an SMTP key (Settings → SMTP & API). Configure:

```bash
EmailSettings__Server=smtp-relay.brevo.com
EmailSettings__Port=2525
EmailSettings__Username=<brevo-smtp-login>
EmailSettings__Password=<brevo-smtp-key>
EmailSettings__SenderEmail=<verified-sender-address>
EmailSettings__SenderName=Blog App
```

Port `2525` matters on hosts that block outbound 587/465 (Render's free tier does);
Brevo accepts STARTTLS there. The SMTP login is shown next to the key in Brevo and is
usually **not** the sender address, which is why `Username` exists. Resend and Mailjet
work the same way: their SMTP username goes in `EmailSettings__Username`, the API/SMTP
key in `EmailSettings__Password`, and a verified sender in `EmailSettings__SenderEmail`.
For Resend, the SMTP username is the literal string `resend` and the password is your
API key. For Mailjet, the SMTP username is your API key and the password is your secret
key.
Once a test email arrives, set `Auth__RequireEmailConfirmation=true` to enforce
confirmation at sign-in.

## Rotation

The JWT signing key and SMTP password were previously committed to this repository. Removing them
from the current files does not remove them from git history. Rotate both credentials (and any
database credential that was ever committed) wherever they are issued, and prefer short-lived,
per-environment secrets going forward.

# 34. OAuth/SaaS Identity Portal (.NET + React)

An ASP.NET Core (`net8.0`) and React TypeScript learning app about login, sessions, refresh tokens, revocation, and security events. It is the .NET twin of `newcodex3-34-oauth-saas-identity-portal`.

**Security status:** this is a teaching scaffold. Login never checks the password, the access token is a constant string, and the session list, events, and logout routes are open to anyone. Refresh tokens *are* random, hashed at rest, and expiry-checked. See the findings table in the upskill notes.

## What is inside

| Path | What it is |
| --- | --- |
| `server/Program.cs` | The whole minimal API in 56 lines: login, refresh, logout, sessions, events |
| `server/OauthSaasIdentity.Api.csproj` | Web SDK, `net8.0`, no package references |
| `client/` | A hardcoded session-list mock; it does not call the API |
| `docs/upskill.md` | Trace, findings, cross-stack comparison, exercises |

Inferred and not run: `dotnet run --project server` with a .NET 8 SDK.

Start with [docs/upskill.md](docs/upskill.md).

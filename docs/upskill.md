# OAuth SaaS Identity .NET Upskill Notes

The whole API is [server/Program.cs](../server/Program.cs): 56 lines of ASP.NET Core minimal APIs (`net8.0`). Like its TypeScript twin (`newcodex3-34-oauth-saas-identity-portal`), it is a teaching scaffold. **It does not authenticate anyone**, and these notes treat each gap as a finding, not a feature. Nothing was built or run for this guide; framework defaults are marked **(verify)**.

## 1. Program.cs Trace

| Lines | What it does | Security reading |
| --- | --- | --- |
| 1-7 | Usings, builder, allow-any CORS | No authentication or authorization services registered |
| 9-13 | Seed session `ses-1` whose refresh token is the literal `"refresh-demo"`; empty `events` | The token's preimage is in the source, so it is a known valid credential |
| 15-22 | `POST /api/login`: mints `rt_` + 24 bytes from `RandomNumberGenerator`, stores `Hash(token)`, logs `login.succeeded`, returns a constant access token, the raw refresh token, and the whole `Session` | **`input.Password` is never read.** Any email (even empty) logs in as `user-1` |
| 24-28 | `POST /api/refresh`: matches the hash, not revoked, **and `ExpiresAt > UtcNow`** | Expiry is enforced (the TypeScript twin forgets it); no rotation |
| 30-36 | `POST /api/logout/{sessionId}`: sets `RevokedAt`, 204 | Anyone can revoke any guessable `ses-N`; repeat calls overwrite the time |
| 38-39 | `GET /api/sessions`, `GET /api/security-events` | Everything, to anyone. `Session.RefreshTokenHash` is a public getter, so it is serialized |
| 42 | `Hash`: SHA-256 over UTF-8, lowercase hex | Right choice for high-entropy tokens |
| 44-53 | `Session` class; only `RevokedAt` is settable | Immutability by default |
| 54-56 | `SecurityEvent` (with `object Metadata`), request records | Every event gets the same ID, `"evt-login"` |

## 2. Findings

| ID | Severity | Finding | Fix |
| --- | --- | --- | --- |
| N-F1 | Critical | No credential check (line 17 onward never touches `Password`) | `PasswordHasher<TUser>` or a PBKDF2 hash with a salt |
| N-F2 | Critical | Constant access token, and no route requires a token | `AddAuthentication().AddJwtBearer(...)` plus `RequireAuthorization()` |
| N-F3 | High | Session list and events are world-readable and include hashes | Filter by `ClaimsPrincipal`; project to a DTO without `RefreshTokenHash` |
| N-F4 | High | Unauthenticated logout of guessable IDs | Ownership check; random IDs |
| N-F5 | High | No rotation or reuse detection | Issue a new token on each refresh; revoke the family on reuse |
| N-F6 | Medium | No input validation (empty email accepted) | Validate, then return a uniform 401 |
| N-F7 | Medium | Duplicate event IDs | `Guid.NewGuid()` |
| N-F8 | Low | `List<T>` mutated from concurrent requests | `lock` or a concurrent collection, then a database |

## 3. Behaviour to Expect (read, not run)

| Request | Expected |
| --- | --- |
| Login with any body containing `email` and `password` | 200 with tokens |
| Missing `User-Agent` | Stored as an empty string. `StringValues.ToString()` on a missing header gives `""` **(verify)** |
| Refresh with an unknown token | `Results.Unauthorized()`: 401, empty body |
| `GET /health` | 404, no route |
| Behind a reverse proxy | `RemoteIpAddress` is the proxy unless forwarded-headers middleware is configured **(verify)** |

## 4. Cross-Stack Comparison

| Concern | .NET (this repo) | TypeScript twin |
| --- | --- | --- |
| Password check | none | none (verified by running it) |
| Input validation | none | email format, password at least 8 |
| CSPRNG | `RandomNumberGenerator` | `crypto.randomBytes` |
| Expiry on refresh | checked | **not checked** |
| Hash output | SHA-256 lowercase hex | SHA-256 hex, so the digests match across stacks |
| Event ID | constant `"evt-login"` | none |
| Framework auth available | `AddAuthentication`, `[Authorize]`, `PasswordHasher` built in | must be hand-rolled or added as packages |

## 5. Exercises

**N1. Password hashing.** Goal: store users with `PasswordHasher<User>.HashPassword` and verify with `VerifyHashedPassword`. Check: a wrong password returns 401 with the same body as an unknown email.

**N2. Real access tokens.** Goal: issue a JWT with `sub`, `sid`, and a 15-minute `exp`, and protect the session, events, and logout routes with `RequireAuthorization()`. Check: those routes return 401 without a token.

**N3. Scope to the caller.** Goal: filter sessions by the `sub` claim and project to `SessionSummary(Id, UserAgent, IpAddress, RevokedAt, ExpiresAt)`. Check: the JSON contains no `refreshTokenHash` property anywhere.

**N4. Rotation with reuse detection.** Goal: add `FamilyId` and `UsedAt` to `Session`. On refresh, mark the session used and issue a new one; on reuse, revoke the whole family. Check: replaying the first token after a successful refresh returns 401 and also invalidates the second token.

**N5. Constant-time compare.** Goal: compare hash bytes with `CryptographicOperations.FixedTimeEquals`. Check: explain why it matters less here (both sides are hashes) than for HMAC signatures.

**N6. Remove the seed credential.** Goal: create `ses-1` only in the Development environment (`app.Environment.IsDevelopment()`). Check: in Production, refreshing with `refresh-demo` returns 401.

## 6. Production Checklist

- Password hashing and verification (N1).
- Refresh tokens in `HttpOnly; Secure; SameSite` cookies, with CSRF protection on the refresh endpoint.
- Rotation and reuse detection (N4).
- MFA enrollment and recovery codes, and a password reset flow that revokes all sessions.
- Organization memberships with per-org roles, kept separate from authentication.
- Persisted security events for login success and failure, refresh, revoke, reset, and MFA changes.

## 7. Interview Prompts

- Why is frontend-only logout insufficient, and what still works after a server-side logout if access tokens are stateless JWTs?
- Why hash refresh tokens at rest, and why is SHA-256 acceptable for them but not for passwords?
- How do org memberships affect authorization?
- Find the critical bug in lines 15-22 (the password is never read).

## Verification Notes

Refined on 2026-10-06 by reading `Program.cs` next to the TypeScript twin, whose behaviour was verified by running it. No `dotnet` commands were run. The client is a hardcoded mock, and its `tsconfig.json` extends a base file that exists only in the parent monorepo.

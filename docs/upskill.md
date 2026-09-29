# OAuth SaaS Identity .NET Upskill Notes

## Core patterns

- Hash refresh tokens and revoke server-side sessions on logout.
- Rotate refresh tokens and detect token reuse in production.
- Keep organization membership separate from authentication.
- Log security events for login, logout, reset, MFA, and suspicious activity.

## Production checklist

- Add password hashing and verification.
- Store refresh tokens in HttpOnly Secure cookies.
- Add refresh token rotation and reuse detection.
- Add MFA enrollment and recovery-code workflows.

## Interview prompts

- Why is frontend-only logout insufficient?
- Why hash refresh tokens at rest?
- How do org memberships affect authorization?

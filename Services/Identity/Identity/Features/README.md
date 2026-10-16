# Identity features

Identity uses ASP.NET Core Identity for password hashing, users and roles, plus short-lived JWT access tokens and hashed rotating refresh tokens.

- Public: register, login, refresh
- Authenticated: current user
- BackOffice/Admin policy: user listing
- Roles: `Customer`, `BackOffice`, `Admin`

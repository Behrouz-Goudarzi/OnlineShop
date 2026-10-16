# Identity migrations

```bash
dotnet ef migrations add <Name> --project Services/Identity/Identity/Identity.csproj --context IdentityDbContext
dotnet ef database update --project Services/Identity/Identity/Identity.csproj --context IdentityDbContext
```

Authentication endpoints:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `GET /api/auth/me`
- `GET /api/users` (Admin/BackOffice policy)

The signing key must come from environment variables or a secret store outside Development. Never commit a production key.

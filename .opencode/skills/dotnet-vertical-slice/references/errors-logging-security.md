# Errors, logging, and security

Read the relevant section when a slice handles validation, domain failure, exception translation,
logging, authorization, input safety, retries, idempotency, or secrets. Use the repository's existing
cross-cutting infrastructure before proposing a new one.

## Results, exceptions, and guards

- Use established result or error objects for routine expected outcomes when the repository uses
  them. Use exceptions for exceptional failures and invariant violations.
- Do not return both an error result and an exception for the same outcome.
- For programmer argument errors, prefer supported BCL guards such as
  `ArgumentNullException.ThrowIfNull`, `ArgumentException.ThrowIfNullOrWhiteSpace`, and
  `ArgumentOutOfRangeException.ThrowIfNegativeOrZero`. Verify target-framework support.
- Use meaningful typed exceptions for distinct business failures that need different handling. Do
  not create one exception class per message.
- Reuse an existing domain exception base. If none exists, propose a minimal base only when common
  handling requires it.
- Keep domain exceptions independent of HTTP, EF, and logging. Use stable error codes and minimal
  safe context. Never include secrets or personal data in a message or property.
- A custom guard such as `OrderAlreadyConfirmedException.ThrowIf(bool isConfirmed)` throws only when
  its condition is true, returns normally otherwise, performs no I/O, and does not mutate state.
  Avoid reflection-based generic guard frameworks.
- Standard argument guards do not replace named business rules. Use a domain-specific exception for
  invalid business state.
- Concrete custom exceptions are normally `internal sealed`. Add an inner-exception constructor only
  when wrapping requires it. Do not add obsolete serialization constructors.

## Catching and mapping

- Catch only errors that can be handled, translated, or enriched meaningfully.
- Preserve stack traces with `throw;`, not `throw ex;`.
- Preserve an original infrastructure exception as `InnerException` when translating it without
  leaking provider details to clients.
- Distinguish request cancellation from failure. Do not log expected `OperationCanceledException` as
  a server error.
- Map expected failures centrally at the HTTP boundary using the repository's exception handler or
  middleware. Use safe `ProblemDetails` conventions: 400 or the established 422 for validation, 401
  for unauthenticated, 403 for forbidden, 404 for missing, 409 for state or concurrency conflict, and
  500 for unexpected failure.
- Do not automatically map every domain invariant or `ArgumentException` to the same status. Classify
  failures deliberately.
- Unknown exceptions return a generic client message and correlation or trace identifier. Never
  expose stack traces, SQL, provider responses, or internal entity shapes.

Illustrative shape only; adapt the name and namespace and reuse any existing base:

```csharp
internal sealed class OrderAlreadyConfirmedException : Exception
{
    public const string ErrorCode = "orders.already_confirmed";

    public OrderAlreadyConfirmedException()
        : base("The order has already been confirmed.") { }

    public static void ThrowIf(bool isConfirmed)
    {
        if (isConfirmed)
            throw new OrderAlreadyConfirmedException();
    }
}
```

## Structured logging

- Inject `ILogger<T>` into application handlers, infrastructure adapters, or centralized exception
  handlers only when it provides useful diagnostics. Keep aggregates, value objects, and pure domain
  services free of logging dependencies.
- Use structured templates with named properties. Do not interpolate user data into the message:
  `logger.LogInformation("Order {OrderId} confirmed", orderId);`.
- Prefer source-generated `LoggerMessage` methods on hot paths when supported. Guard expensive
  argument construction with `IsEnabled`.
- Choose levels deliberately. Validation, not-found, and request cancellation are not automatically
  Error events.
- Pass an unexpected exception as the first logging argument. Log it once at the owning boundary.
- Use the existing tracing context for correlation. Treat client-supplied correlation values as
  untrusted input and never as authorization evidence.
- Never log passwords, tokens, authorization headers, cookies, payment credentials, connection
  strings, complete request or response bodies, or entity graphs. Minimize and redact personal data.
- Log durable success only after the relevant transaction commits. Distinguish accepted, persisted,
  committed, and externally delivered states.
- Avoid per-row or per-loop noise. Application logs are not a transactional audit trail.
- Configure sinks, retention, access control, redaction, and production levels centrally. Do not add
  a provider-specific logging package or configure sinks inside a slice.

## Security

Apply controls to the actual attack surface. Do not add unsupported infrastructure merely to satisfy
a checklist.

- Require authentication and least-privilege authorization for non-public operations. Mark
  intentionally anonymous endpoints explicitly.
- Enforce resource-level access and tenant isolation on reads and writes, not just route-level roles.
  Follow the established 403/404 policy.
- Bind explicit request DTOs. Allowlist mutable fields and derive ownership, privileges, prices, and
  other security-sensitive values from trusted server state.
- Validate lengths, ranges, enum values, pagination, uploads, and request-size limits.
- Bound expensive queries and user-controlled sorting or filtering. Allowlist SQL identifiers and
  never concatenate untrusted SQL.
- Use HTTPS, configured secret stores, least-privilege credentials, and startup options validation.
  Never commit credentials, disable certificate validation, or invent password or cryptographic
  algorithms.
- For cookie-authenticated state-changing requests, use the framework's antiforgery protection. CORS
  is neither authorization nor CSRF protection. Never mutate state through GET.
- For outbound URLs and files, prevent SSRF and path traversal with allowlists, controlled roots,
  redirect checks, and network restrictions as appropriate.
- Validate upload size, type, and content. Store uploads outside executable public paths.
- Apply rate limits, timeouts, bounded concurrency, and cancellation at appropriate boundaries.
- Use approved idempotency and replay protection for payment and other repeat-sensitive commands.
  Retries must not duplicate business effects.
- Preserve output encoding and safe content types. Do not interpret untrusted text as HTML or code.
  Do not deserialize untrusted data with unrestricted runtime type activation.
- Minimize retained personal data. Protect sensitive data in transit and at rest through approved
  infrastructure.
- Audit security-sensitive actions without recording secrets. Keep durable audit separate from normal
  logging.
- Review new dependencies and available vulnerability checks. Report only the security checks that
  were actually performed.

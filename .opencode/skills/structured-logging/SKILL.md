---
name: structured-logging
description: Apply ILogger-based structured logging in the stated scope with stdout output, named properties, correct levels and no secrets. Use when adding or reviewing logging in a handler, adapter or boundary.
---

# Structured logging

## When to use

- A handler, adapter, endpoint or exception boundary needs diagnostics.
- A request asks to add logging, fix log noise, or configure the scope's output.

## Refuse when

- The log line would be the only record of a business fact that belongs in the database.
- The payload contains a password, token, authorization header, cookie, payment credential, connection
  string, complete request body or entity graph. Log the identifier and redact the rest.
- The request asks to add a logging provider package or to configure sinks inside a slice. Sinks and
  retention are configured centrally in the host.
- The target is an aggregate, value object or pure domain service. Keep the domain free of logging.

## Procedure

1. Inject `ILogger<T>` where it belongs: application handlers, infrastructure adapters, or the centralized
   exception handler. Never into entities or value objects.
2. Use a structured template with named properties. Never interpolate user data into the message:
   ```csharp
   logger.LogInformation("Order {OrderId} confirmed for channel {ChannelId}", orderId, channelId);
   ```
3. Choose the level deliberately:
   - `Information` for a completed business step,
   - `Warning` for an expected rejection or a retried call,
   - `Error` only for an unexpected failure, with the exception as the first argument,
   - `Debug`/`Trace` for diagnostics, guarded by `IsEnabled` when argument construction is expensive.
4. Pass the exception object as the first logging argument. Log it once, at the owning boundary; do not
   log and rethrow at every layer.
5. Log durable success only after the unit of work commits. Distinguish accepted, persisted and delivered.
6. On hot paths prefer `LoggerMessage` source-generated methods when the target framework supports it.
7. Keep output on **stdout** through the host's console logger. Do not add a file sink, a provider package
   or a per-slice configuration. Do not disable the console provider for Application logs.
8. Never log per-row or per-loop noise; a loop logs one summary, not N lines.
9. Treat client-supplied correlation IDs as untrusted input, never as authorization evidence.

## Scope of the logger

Write the scope explicitly in the report and in the code location:

- **Slice scope** — the handler and its validator: request identifiers, outcome, duration.
- **Adapter scope** — the ACL implementation: provider name, endpoint name, status code, elapsed time.
- **Boundary scope** — the exception handler and middleware: status, error code, correlation id.

Do not add a second logger in a layer that already logs the same event.

## Verify

- The changed scope uses `ILogger<T>` with named placeholders; `Select-String` finds no interpolated
  message (`$"` inside a `Log*` call).
- No secret, token, connection string or full body appears in a log call.
- One log per event, at the correct level.
- State where output goes: the host's console logger to stdout.

## Bounded scan

Read only: the changed scope files, the host's logging configuration (`appsettings*.json`,
`Program.cs`), the centralized exception handler, and the documentation reached through the index chain.
Do not scan every `ILogger` usage in the solution. When the request says `refactor`, scan only the named
scope.

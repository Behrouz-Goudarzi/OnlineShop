---
name: exception-handling-pattern
description: Apply the repository's exception strategy — no local try-catch, dedicated exceptions with Persian messages, stable error codes, correct HTTP status and the ThrowIf guard pattern. Use when implementing or refactoring failure paths.
---

# Exception handling pattern

## When to use

- A command, query, domain behavior or adapter introduces a failure path.
- A request asks to replace `try-catch`, add a domain exception, or map failures to HTTP status codes.
- A slice needs to distinguish business failures from unexpected faults.

## Refuse when

- No business rule or failure condition was stated. Do not invent a rule to justify an exception.
- An existing exception already covers the condition; reuse it instead of adding a near-duplicate.
- The condition is a plain argument error: use `ArgumentNullException.ThrowIfNull`,
  `ArgumentException.ThrowIfNullOrWhiteSpace` or `ArgumentOutOfRangeException.ThrowIf*`, or
  `Guard.NotEmpty` / `Guard.Positive` from `OnlineShop.Shared.Kernel`.
- The request asks to catch an exception locally only to log and rethrow. That is noise; map centrally.

## Procedure

1. Classify the failure before writing code:
   - Argument or shape error → BCL `ThrowIf*` / `Guard`. No custom type.
   - Violated business invariant → dedicated domain exception.
   - Missing resource → not-found exception or result.
   - Conflict with stored state → conflict exception.
   - Unexpected infrastructure fault → let it bubble; map once at the boundary.
2. Declare one exception per **condition**, never one per message. Keep it `internal sealed`, derive from
   the repository's existing domain base (or `Exception` when none exists), and add no serialization ctor:
   ```csharp
   internal sealed class {Condition}Exception : Exception
   {
       public const string ErrorCode = "{module}.{condition}";

       public {Condition}Exception()
           : base("پیام فارسی روشن برای کاربر.") { }

       public static void ThrowIf(bool condition)
       {
           if (condition)
               throw new {Condition}Exception();
       }
   }
   ```
3. Use the `ThrowIf` pattern at the call site. `ThrowIf` throws only when the condition is true, performs
   no I/O, mutates no state, and returns normally otherwise:
   `{Condition}Exception.ThrowIf(order.IsConfirmed);`
4. **Do not write `try-catch` in a handler, endpoint, aggregate or local method.** Let exceptions
   propagate to the single boundary that maps them. The only allowed `catch` is inside a centralized
   exception handler or middleware, or where an infrastructure failure must be translated with its
   `InnerException` preserved.
5. Give every custom exception a stable Latin `ErrorCode` and a Persian user-facing message. Never include
   secrets, tokens, SQL, connection strings, provider payloads or personal data in a message or property.
6. Map at the boundary into `ProblemDetails`:
   - `400` validation or malformed input, `401` unauthenticated, `403` forbidden, `404` missing,
   - `409` state or concurrency conflict, `500` unexpected.
   Do not map every exception to one status; classify deliberately.
7. Log once, at the owning boundary, through `ILogger<T>` per `structured-logging`. Do not log expected
   `OperationCanceledException` as an error.
8. Preserve stack traces with `throw;`, never `throw ex;`.

## Verify

- `Select-String -Pattern '\btry\b'` over the changed slice returns no local `try-catch`.
- Every new exception has a unique `ErrorCode` and a Persian message.
- Each condition maps to a deliberate status code; state the mapping in the report.
- A focused test asserts the throw for at least one new invariant.

## Bounded scan

Read only: the changed slice or aggregate, the module's existing exception types, the repository's
exception handler or middleware, `Shared/Shared/Kernel/Guard.cs`, `Result.cs`, the relevant test file,
and the documentation reached through the index chain. Do not scan the whole solution for `catch`
blocks. When the request says `refactor`, scan only the named area.

---
paths:
  - "src/AstroLab.Api/**"
  - "src/AstroLab.Core/Result/**"
  - "src/AstroLab.Infrastructure/**"
---

# Errors and exception handling

- **`Result<T>` for every caller-handleable failure:** validation failures from domain operations, missing data,
  unsupported capabilities, expected archive and infrastructure failures. Any reasonably anticipated failure has
  an explicit `Result<T>` representation.
- **Exceptions only** for genuinely exceptional infrastructure, native or process failures and for programmer
  misuse (`ArgumentException` and friends). Never for domain validation, scientific failures, invalid FITS data
  or other normal control flow.
- **`Error`** is a `readonly record struct` of a stable machine-readable code, a human-readable message and an
  `ErrorCategory`. The constructor rejects an empty code or message. Use the named constructors (`Validation`,
  `NotFound`, `Conflict`, `Unauthorized`, `Infrastructure`, `NotImplemented`, `Cancelled`, `Unexpected`) and the
  existing `Result<T>` operations (`Map`, `Bind`, `Ensure`, `MapError`, `Match`) rather than a new mechanism.
- **`NotImplemented`** is a deliberately unavailable capability and maps to 501. Use it instead of a placeholder
  result or an unverified request.
- **Error contract:** RFC 7807 `application/problem+json` for every failure the API produces:
  `AddProblemDetails` + `RequestValidationExceptionHandler` + `GlobalExceptionHandler` + `UseStatusCodePages`.
  `AddProblemDetails` alone leaves a routing 404 with an empty body. `UseStatusCodePages` is wired in
  `Program.cs`, and every problem document carries a `traceId` extension.
- **`Program.cs`** sets `RouteHandlerOptions.ThrowOnBadRequest = true` so missing or invalid parameters behave the
  same in every hosting environment. `RequestValidationExceptionHandler` maps request-bound argument exceptions
  and `BadHttpRequestException` to 400 with fixed detail text: at most the parameter name, never the exception
  message, which can quote what the caller sent. An `Error` message returned through `ToProblem()` is client-facing:
  keep it free of request values.
- **`GlobalExceptionHandler`** is the safety net, not a replacement for `Result<T>`: it logs the full exception
  server-side and returns generic `ProblemDetails`, HTTP 500, title `unexpected_error`. Never expose stack traces
  or raw exception messages.
- **Native errors:** `CfitsIoErrorMapper` converts CFITSIO status into `Error`. Native status codes and raw
  native text never reach a client.

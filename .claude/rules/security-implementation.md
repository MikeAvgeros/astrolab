---
paths:
  - "src/**/*.cs"
  - "src/**/appsettings*.json"
---

# Security rules for code and configuration

The stance (no own auth, identity, secrets) is in `security.md`.

- **Uploads** are capped by `Storage:MaxUploadSizeBytes` and streamed to staging. Never buffer a body to inspect
  it. Validate a staged FITS file before anything reads it.
- **Outbound calls** go only to the configured archive and catalogue base addresses (`Archives:*`,
  `Catalogues:Vizier`). A caller-supplied value never becomes a host or URL. Product URLs come from the
  archive's own documented product responses (`archives.md`).
- **Information leakage:** `problem+json` carries fixed text, never exception messages, stack traces, request
  values or native (CFITSIO) error text.
- **CORS** is configured from the `Cors:AllowedOrigins` setting (comma-separated; `*` or empty allows any origin). The default lists only the local web UI origins. The web UI itself is same-origin through the Vite proxy or nginx.
- **Header-derived sizes** (FITS) are untrusted: validate and bound them before any I/O (`fits-and-native.md`).

## Logging

Applies to every `ILogger` call.

- Named properties in templates, never interpolated strings.
- **Never log request or response bodies, query strings, uploaded file contents or tokens.** Uploaded datasets
  may be unpublished observations.
- **Never attach a handled exception to a log entry or log `Exception.Message`:** it can quote what the caller
  sent. Only an unexpected failure (500) attaches its exception, in `GlobalExceptionHandler`.

---
paths:
  - "src/AstroLab.Tests/**"
---

# Testing rules

xUnit v3 on Microsoft Testing Platform (`global.json`); keep that configuration. Use Shouldly for assertions and
NSubstitute for substitutes if you add either; never Moq or FluentAssertions (`CLAUDE.md`, Licensing). Do not add a
second mocking or assertion library. Look at a neighbouring test before writing one.

| Folder | Covers |
| --- | --- |
| `Core/` | Pure algorithms, `Result<T>`, capability detection, WCS, source detection |
| `Infrastructure/` | Native buffer ownership and disposal, FITS header and pixel reading, archive parsing and product selection, streaming, cancellation, rendering |
| `Features/` | The API in memory: binding, validation, status codes, DTO mapping, `Result<T>` to HTTP, exception handling |

- **Run:** `dotnet test src/AstroLab.Tests`, narrowing with `--filter "FullyQualifiedName~<name>"`. Compiling is not
  validation.
- **Group consecutive assertions** in `ShouldSatisfyAllConditions(...)` or `Assert.Multiple(...)`.
- **Core tests cover** normal scientific cases with known or independently verified results, boundaries, invalid
  input and expected `Result<T>` failures, empty input, NaN and infinity where meaningful, zero and negative values,
  malformed or incomplete metadata, capability mismatches, and invariants (symmetry, monotonicity, round trips). Do
  not loosen tolerances to pass. Add a regression test with every capability or classification bug.
- **FITS fixtures:** multiple HDUs, mixed image and table files, irrelevant tables, missing and malformed
  metadata, WCS present and absent.
- **No live ESO, MAST or VizieR in the default run.** Tests that hit a real archive are separate and never
  required for a local build. Prefer deterministic fakes and bounded waits to sleeps.
- **Native-library tests skip dynamically** when CFITSIO cannot be loaded, rather than failing a machine without it.
- **`WebApplicationFactory<IApiMarker>`, not `Program`**, with `IApiMarker` a marker type in the Api project so
  `Program` need not be `public partial`. Existing tests still use `Program`: switch when you touch them.
- **Coverage target is 80% line and branch, and nothing enforces it.** Read the coverage report and say which
  figure you read; never claim a gate passed. Exclude untestable startup wiring with `[ExcludeFromCodeCoverage]` on
  the type, never by path glob, so each exclusion is a visible line a reviewer can challenge.
- Allocation and performance tests protect only genuinely hot algorithms (`science-and-performance.md`).
- Do not weaken assertions or delete tests to get green. A refactor changes tests only where behaviour changes.
- **Report honestly:** state commands run, exit codes and failures; separate pre-existing failures, environment
  blockers and unrun checks. Never claim verification that did not happen.

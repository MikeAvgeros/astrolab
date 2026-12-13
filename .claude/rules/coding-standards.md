---
paths:
  - "src/**/*.cs"
  - "src/**/*.csproj"
  - "Directory.Build.props"
  - ".editorconfig"
---

# C# standards

The root `.editorconfig` sets the style, with `error` severity on `IDE0011` braces, `IDE0290` primary
constructors, `IDE0161` file-scoped namespaces and `IDE0130` namespace matches folder. It is **not yet enforced
at build time**: `Directory.Build.props` does not set `EnforceCodeStyleInBuild`, and existing code still breaches
`IDE0290` and `IDE0011`. The build will not catch a breach, so check your own diff and the IDE. Fix the code;
never demote a rule or suppress a warning to get past one. Platform, package and licensing rules are in
`CLAUDE.md`.

## Structure

- **File-scoped namespaces.** Namespace segments after the project root mirror the folder path exactly
  (`src/AstroLab.Api/Features/Fits/Upload/` -> `AstroLab.Api.Features.Fits.Upload`).
- **One primary type per file.** Exceptions: an interface lives in the same file as its implementation,
  declared above it, and is split out only when a second real implementation lands (a test double is not one);
  an extension container may share a file with its type.
- **Primary constructors wherever a type takes dependencies or values.** Capture the parameter directly; add a
  field only when the value must be transformed or the parameter would be mutated.
- **Extension members use C# 14 `extension` blocks**, not `this` parameters, in new code. One block per receiver.
- **Concrete classes are `sealed`** unless designed for inheritance, which needs an explicit decision and a
  comment saying why. Records are `sealed record`; `readonly record struct` is never `sealed`. Abstract and
  static types are exempt.
- **Prefer `static`:** a method using no instance state is `static`, and a class of only such methods is a
  `static class` (interface implementations and overrides are exempt).
- **Smallest accessibility that works:** `private`, then `internal`, `public` only when another assembly needs
  it. Tests are not a reason to make something `public`: use `InternalsVisibleTo`.
- **Method order:** public before private; private methods in the order they are used, a method before the
  private methods it calls. Do not reorder unrelated methods in a focused change.
- **Registration extensions** (`Add...`, `Map...`, `Use...`) return `void` unless a caller really chains the result.

## Records and contracts

- **DTOs, configuration, value objects and measurement results are `sealed record`s** with `required` properties
  and `{ get; init; }`, never `= null!;` to silence nullability. Small values may be a `readonly record struct`.
- **Contracts are immutable.** Anything crossing a boundary or shared has no public setters and no mutable
  collections: expose `IReadOnlyList<T>`, `IReadOnlyDictionary<K,V>` or `IReadOnlyCollection<T>`, and change a
  value with `with`. Core hot-path numerical types may use arrays or spans (`science-and-performance.md`). The
  one exception is a type the options binder must populate: keep `init` and `required` and never mutate it after.
- **Do not use the null-forgiving operator (`!`).** It hides a model lying about its nullability. Make the
  property `required`, narrow the type, or add the `is not null` guard. `<Nullable>enable</Nullable>` everywhere.

## Control flow

- **Pattern matching over type checks, casts and flag tests:** `is null`, `is not null`, `is { }`, `is T t`,
  `switch` expressions, relational and `and`/`or`/`not` patterns, instead of `== null`, `as` plus a null check,
  `(T)x`, and `if`/`else if` ladders mapping one value to another. Name a local if a pattern needs a comment.
- Early returns for guards over nesting. Keep methods focused; about 30 lines is a refactoring signal.
- **LINQ or loops by workload:** LINQ where it reads better at no measured cost; explicit loops in numerical,
  pixel and buffer hot paths. Never avoid LINQ just because it is "slow".
- No redundant parentheses and no optional trailing commas. Separate logical statements with a blank line, but
  none just inside or before a closing brace.

## Async

- Methods returning `Task` or `ValueTask` end in `Async`, interface members included.
- Accept a `CancellationToken` on every async path that can take one and pass it down. Do **not** add
  `ConfigureAwait(false)`. No sync-over-async (`.Result`, `.Wait()`) and no `async void`. Do not turn caller
  cancellation into a server error.

## Configuration and literals

- Bind configuration to records validated with Data Annotations and `ValidateOnStart()`. Read eagerly only when
  the value is needed before the container exists; otherwise resolve it from DI so a `WebApplicationFactory`
  override applies.
- **Deployment defaults live in configuration, not a `const`:** URLs, timeouts, limits. Domain-significant
  *scientific* literals (thresholds, scaling factors, coefficients, buffer sizes, fallbacks) are named
  `private const` fields. Obvious `0`, `1`, `2` indices and bounds are exempt.

## Comments and XML docs

**Be brief.** The code shows *what*; write only what it cannot, one or two sentences of *why*. A longer comment
records a decision a future reader would otherwise reverse. If a sentence would survive deleting, delete it. No
XML docs on DTOs or records. No comments explaining obvious code.

## Packages and libraries

BCL first, then an existing dependency. Keep third-party types out of public surfaces unless the dependency is an
intended boundary. Package, versioning and licensing rules are in `CLAUDE.md`.

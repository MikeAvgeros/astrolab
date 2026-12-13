# CLAUDE.md — astrolab

Conventions and guardrails for this repository. The detailed rules are in `.claude/rules/`, each fact in one
owning file; there is no separate specification document. General C#, security and source-control rules were
aligned to `workbench-bff-api-com` `main` @ `6b2a3a7`; where they conflicted, workbench won, except the test
framework: astrolab deliberately stays on xUnit v3, not NUnit. Update this when they are re-synced. [`README.md`](README.md) documents the running API.

## What this is

A .NET 10 / C# 14 RESTful API for downloading, storing, parsing, analysing and visualising FITS astronomical
datasets from ESO and MAST archives and direct uploads, plus a React SPA in `web/`. Architecture:
**Functional Core, Imperative Shell**, **vertical slices** with **REPR** endpoints, and `Result<T>` for expected
failures.

**Placement rule.**

- What a result *means* (scientific and domain logic, validation, invariants) belongs in `AstroLab.Core`.
- How data is *obtained or emitted* (I/O, native interop, archives, storage, encoding, rendering) belongs in
  `AstroLab.Infrastructure`.
- How it is *exposed* (HTTP contracts, orchestration) belongs in `AstroLab.Api`. How it *looks* belongs in `web/`.

## Commands

```bash
dotnet build AstroLab.slnx
dotnet test src/AstroLab.Tests --filter "FullyQualifiedName~<name>"   # smallest loop first
dotnet test src/AstroLab.Tests                                        # then everything
dotnet run --project src/AstroLab.Api
npm run build                                                         # in web/: type-check and bundle
docker compose up -d --build                                          # API :8080, web UI :3000
```

Run the container too when native dependencies or deployment are touched. Compiling alone is not validation.

## Layout

| Path | Contents |
| --- | --- |
| `src/AstroLab.Core` | Pure scientific logic: `Fits`, `Imaging`, `Photometry`, `Astrometry`, `Spectroscopy`, `TimeSeries`, `Sources`, `Catalogues`, `Result` |
| `src/AstroLab.Infrastructure` | `Archives` (ESO, MAST), `Catalogues` (VizieR), `Fits` (CFITSIO adapter), `ImageRendering`, `Storage` |
| `src/AstroLab.Api` | `Program.cs`, the two exception handlers, `Features/` (one folder per feature area, one per endpoint) |
| `src/AstroLab.Tests` | `Core/`, `Infrastructure/`, `Features/`; see `.claude/rules/testing.md` |
| `web/` | React SPA over the OpenAPI document (Vite proxy locally, nginx in Docker) |
| `native/<rid>/`, `storage/` | Gitignored CFITSIO binaries and staged FITS files |

## Platform and tooling: non-negotiables

- **.NET 10** (`net10.0`), C# 14, SDK-style projects, `.slnx` solution.
- **Central Package Management.** A `PackageReference` never carries a `Version`; add a `PackageVersion` line to
  `Directory.Packages.props`. Not yet in place: that file does not exist, so create it for all projects before
  adding or changing a package. Never leave a package floating as a transitive dependency.
- **Adding or changing a NuGet package.** Look up the latest stable version on nuget.org (or
  `dotnet list package --outdated`); never use a version remembered from training data. Prefer the BCL or an
  existing dependency. Keep third-party types out of public surfaces unless it is an intended boundary. A new
  package still needs approval.
- **Line endings are LF** (`.editorconfig`). `.gitattributes` still says CRLF; see "Existing code" below.
- **DI:** native `Microsoft.Extensions.DependencyInjection` only.
- **Serialisation:** `System.Text.Json`. Never Newtonsoft.Json.
- **HTTP:** `IHttpClientFactory` and typed clients. Never a hand-constructed `HttpClient`.
- **No data store.** Do not add a database, cache or queue without a decision.

## Detailed rules (`.claude/rules/`)

A rules file with a `paths:` list loads when Claude reads or edits a matching file, not at session start;
`security.md` has no `paths:` and loads every session. When planning or reviewing, read the relevant file
explicitly. A more specific rule overrides a general one.

| File | Loads for | Covers |
| --- | --- | --- |
| `security.md` | every session | No own auth, secrets, no production actions |
| `security-implementation.md` | `src/**/*.cs`, `appsettings*.json` | Logging, uploads, outbound calls, information leakage |
| `coding-standards.md` | `src/**/*.cs`, `*.csproj`, `Directory.Build.props`, `.editorconfig` | C# conventions, records, async, configuration, comments |
| `architecture.md` | `Api`, `Core`, `Infrastructure`, `web/` | FCIS layers, slices, DTOs, validation, visualisation |
| `errors.md` | `Api`, `Core/Result`, `Infrastructure` | `Result<T>`, exceptions, problem+json, global handling |
| `fits-and-native.md` | `Core/Fits`, `Core/TimeSeries`, `Core/Spectroscopy`, `Infrastructure/{Fits,Storage}`, `Api/Features/Fits` | Capability model, header bounds, CFITSIO ownership and marshaling |
| `science-and-performance.md` | `Core`, `Infrastructure`, `Api/Features` | Scientific correctness, units, uncertainty, allocation and streaming |
| `archives.md` | `Infrastructure/{Archives,Catalogues,Storage}`, `Api/Features/{Archives,Catalogues}` | ESO, MAST, VizieR contracts, downloads |
| `testing.md` | `src/AstroLab.Tests/**` | Framework, what to cover, coverage, reporting |
| `deployment.md` | `Dockerfile`, `docker-compose.yml`, `web/Dockerfile`, `native/**`, `storage/**` | Image, CFITSIO build, storage persistence |

`.claude/review-guidelines.md` is read by the review skills; it is not loaded automatically. Skills in
`.claude/skills/` are workflows: use one when it clearly applies, and the rules win if they conflict.

## Licensing: do not introduce these

| Package | Rule |
| --- | --- |
| **AutoMapper** | Not used. Manual mapping. (Commercial from v15.0, and past versions have had vulnerabilities) |
| **MediatR** | Not used. If it ever is, stay below v13.0 |
| **FluentAssertions** | Not used. Commercial from 8.0.0. Use Shouldly |

If something appears to require a commercial version, raise it rather than upgrading.

## Source control

`main` is protected; never commit to it directly (branch first).

**Ask before any git commit.** Staging and committing are not done without the developer's explicit approval of
the commit and its message, even when the change itself was asked for.

**Commit in multiple logical groups by feature or logic, not by technical layer.** Each commit carries one change
a reviewer can read as a unit. Stage files per group with explicit paths, never `git add -A`.

**Before raising a PR (`gh pr create`), run the `benefits-dotnet-review` skill on the branch diff against
`origin/main`** and report its findings first. Fix or explicitly acknowledge anything High before creating the
PR. Never use `benefits-dotnet-review-ci` locally. It lives in
[`benifex/benefits-ai-ben`](https://github.com/benifex/benefits-ai-ben), not in this repo; if it is not listed,
say so and run the `code-review` skill instead.

## Repository-specific guardrails

1. **A FITS file is not one type.** It can expose several capabilities. Detect them in Core, and gate each
   analysis on the capability it needs (`fits-and-native.md`).
2. **Never fabricate science.** No invented measurements, uncertainties, metadata or placeholder results. Use the
   existing `NotImplemented` (501) result for a capability that does not exist.
3. **Never guess an archive endpoint or download URL.** Use documented product mechanisms (`archives.md`).
4. **Expected failures are `Result<T>`**, not exceptions (`errors.md`). Never add a per-feature failure mechanism.
5. **Large data is streamed and owned deterministically.** No whole-file `byte[]`; native handles and buffers are
   disposed in Infrastructure.
6. **Do not scaffold speculatively.** Reuse the closest existing slice, type and pattern before adding an
   abstraction, project, dependency or endpoint. An empty layer is dead code that still has to be reviewed.
7. **Keep changes small and coherent.** Understand why code is structured as it is, preserve behaviour and public
   contracts unless the task changes them, and do no unrelated cleanup.
8. **Rules and code change together.** A change to documented architecture or conventions updates the owning rule
   file in the same commit. `README.md` documents behaviour; the rules say how to build it.

## Existing code

Parts of the code predate these rules: primary constructors, `required`/`init` records (many records use a private
constructor, `{ get; }` and `[JsonConstructor]`), interfaces in their own files, mostly `public` types,
`WebApplicationFactory<Program>`, CRLF in `.gitattributes`, and style rules the build does not enforce yet
(`EnforceCodeStyleInBuild` is off). Follow the rules in new and edited code and convert an old construct when you
are already editing its file; never as a sweeping change. Where nearby code differs from a rule, the rule decides.

## Before finishing

Inspect the diff for unintended changes and against the rule files for the areas touched. Run the narrowest tests,
then the full suite, then the build, and say what you ran and what you did not. Check for unnecessary allocations,
abstractions, dependencies and comments, and confirm no placeholder scientific behaviour crept in.

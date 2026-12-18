---
paths:
  - "src/AstroLab.Api/**"
  - "src/AstroLab.Core/**"
  - "src/AstroLab.Infrastructure/**"
  - "web/**"
---

# Architecture rules

**Functional Core, Imperative Shell.** Dependency direction: `Api` -> `Infrastructure` -> `Core`, and `Api` ->
`Core`. `Tests` reference all three. Core never references Infrastructure or ASP.NET Core. A new project or major
boundary needs a real separation of responsibility, deployment, dependency or ownership.

## Layers

- **Core** is pure and deterministic: models, value types, algorithms, validation, `Result`/`Error`, and pure
  FITS *metadata* interpretation. No disk, network, native interop, mutable global state, or representation
  concerns (PNG, JSON, HTTP). Static pure functions where practical.
- **Infrastructure** owns every external side effect: filesystem, native interop and memory, network, archive
  and catalogue protocols, FITS file access, image encoding, concrete rendering.
- **Api** is thin vertical slices over Core and Infrastructure and owns the HTTP contracts. It implements no
  scientific or domain calculation. If one starts accumulating in a handler, move it to the right layer.

## API slices (REPR)

- `Features/<Feature>/<Leaf>`: a feature is a route group, a leaf is one self-contained endpoint with its own
  request and response records, mapping and result mapping. Namespace `AstroLab.Api.Features.{Feature}.{Leaf}`.
- **Request flow:** receive and validate HTTP input, resolve Infrastructure resources, invoke Core, map
  `Result<T>` to the response. Endpoints stay orchestration code.
- **Registration is by convention.** A leaf's endpoint is an `internal sealed` class implementing
  `IApiEndpoint<MapXEndpoints>` (`MapEndpoint(IEndpointRouteBuilder app)`), where `MapXEndpoints` is the feature's
  `IApiEndpointGroup` (route prefix and tags, in `Features/<Feature>/Map<Feature>Endpoints.cs`; the registration
  types live in `Features/Registration`). `MapApiEndpoints()`
  finds and maps them all, so a new endpoint needs no registration in `Program.cs`.
- **Return `TypedResults`, never `Results`.** Handlers return `IResult`, so each endpoint states its contract in the
  route chain: `.WithName(...)` (a unique PascalCase operationId), `.Produces<TResponse>()` (a file or binary body is
  `.Produces<Stream>(200, "<content type>")`), and `.ProducesApiProblems(...)` for the problem+json statuses it can
  return. A `Location` header is built with `TypedResults.CreatedAtRoute` and a name from `RouteNames`, not a string.
  DTO type names are unique across the API, because the OpenAPI schema id is the bare type name.
- **Every HTTP response is an API DTO record.** Never return a Core or Infrastructure model. Shared boundary
  enums are fine when they are API discriminators rather than domain models.
- **Validation:** external input (HTTP, uploads, archive responses) is validated before use. A domain type
  enforces its own invariants at its boundary and never exists in an invalid state. A body-bound request is
  validated by the endpoint through its `Validate()`; `RequestValidationExceptionHandler` maps the resulting
  `ArgumentException` to 400. After that, domain failures are `Result<T>` (see `errors.md`).
- Slices do not reference each other. Move code to a shared place only when a second slice needs it.
- Find the closest existing slice and follow its structure before adding one.

## Visualisation

Visualisation is an Infrastructure/Api concern: Core produces scaled values, statistics, measurements and
coordinates; `Infrastructure/ImageRendering` encodes them (`PngRenderer`). Core must not know about PNG, JPEG,
codecs, HTTP image responses or browser representations. The same split applies to spectrum plots, light curves,
composites and overlays.

## Web client

`web/` is a React SPA outside the .NET solution. It contains no scientific logic and uses the API only through its
public HTTP contract. It builds its forms from the OpenAPI document, so `/openapi/v1.json` is served in every
environment (Swagger UI stays development-only) and API changes need accurate OpenAPI metadata.

## Decisions

- **Do not scaffold speculatively:** no interface, base class, project, dependency or extension point for a
  hypothetical requirement.
- **No data store.** Datasets stage on the local filesystem. Do not add a database, object store or queue for
  persistence without a decision.
- A change to documented architecture updates the rule file that owns it in the same commit.

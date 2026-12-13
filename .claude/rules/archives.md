---
paths:
  - "src/AstroLab.Infrastructure/Archives/**"
  - "src/AstroLab.Infrastructure/Catalogues/**"
  - "src/AstroLab.Infrastructure/Storage/**"
  - "src/AstroLab.Api/Features/Archives/**"
  - "src/AstroLab.Api/Features/Catalogues/**"
---

# Archive and catalogue integration rules

**Verify, do not guess.** Archive APIs are external contracts, not predictable URL schemes. Inspect the existing
client and tests, and use the documented product or DataLink mechanism. Never build an endpoint or download URL
from a plausible pattern. If a capability's contract is genuinely unknown, return `Error.NotImplemented(...)`
rather than sending an unverified request.

## Shape

- Wire DTOs (`EsoTapResponse`, `MastMashupRequest`, ...) stay in Infrastructure and map to shared records
  (`ArchiveObservation`, `ArchiveDownload`). Optional metadata (collection, product type, calibration level,
  RA/Dec, exposure, wavelength range, proposal, data rights) stays `null` when the archive omits it.
- Per archive, **separate typed `IHttpClientFactory` clients** for metadata and query (`*ArchiveApiClient`) and for
  large downloads (`*ArchiveDownloadClient`), so query resilience never applies to a large transfer.
  `I{Eso,Mast}ArchiveClient` remains the application-facing abstraction and orchestrates both.
- Archive-specific operations (MAST `ResolveTargetAsync`, `GetProductsAsync`, `DownloadAsync(MastProduct, ct)`)
  extend the archive's own abstraction, never the shared interface.
- Add deterministic tests for response mapping and product selection.

## Queries

- `SearchAsync` translates every supported `ArchiveSearchQuery` filter (`Target`, `Instrument`, `From`, `To`,
  `MaxResults`, ...) into the archive's native query. A filter is never silently dropped. MJD filters use the shared
  `ModifiedJulianDate` conversion.
- **Fail closed:** an unrelated 2xx, or a payload that does not match the contract, is a failure, never an empty
  result.
- ESO date filtering is observation overlap: `t_max >= From` and `t_min <= To`. ESO tabular mapping resolves columns
  by name and tolerates missing columns, nulls, optional fields and string-or-number JSON primitives.
- MAST: resolve a target name to sky coordinates before positional search where appropriate; do not rely on
  textual name matching alone.

## Downloads

- Stream with `ResponseHeadersRead` straight to staging, propagate cancellation, respect backpressure, dispose
  pipeline resources (`System.IO.Pipelines` is allowed). Never buffer a whole FITS file.
- **No automatic retries** of large downloads unless safe resumability exists. Use timeouts suited to legitimate
  large transfers.
- `DownloadAsync(string)` discovers the observation's real products and downloads the selected product's actual
  `DataUri` (`MastProductSelectionPolicy`, `EsoProductSelectionPolicy`). It never derives a filename or URL from an
  identifier: an ESO `dp_id` is not a filename. Prefer a public, science-grade, calibrated FITS product over raw
  or intermediate data where the archive exposes the distinction.

## VizieR

- Table names are catalogue-native. **Never hard-code RA, Dec, identifier or magnitude column names:**
  `VizierTapClient` discovers them from `TAP_SCHEMA.columns` by IVOA UCD1+ (`pos.eq.ra`, `pos.eq.dec`,
  `meta.id`/`meta.record`, `phot.mag`), preferring a candidate also tagged `meta.main`.
- Magnitude is optional: with no magnitude column the query selects literal `NULL` and
  `CatalogueRecord.Magnitude` is `null`.
- Responses are VOTable XML; `VoTableParser` matches elements by local name to tolerate namespace differences.
  `QUERY_STATUS=ERROR` is an Infrastructure failure even on HTTP 200, and a response with no recognisable `TABLE`
  fails closed.
- `CatalogueCrossMatcher.Match` is pure Core: nearest candidate per source across the requested catalogues, via
  `AngularSeparation`, within the radius, omitting sources with none.

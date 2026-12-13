---
paths:
  - "src/AstroLab.Core/Fits/**"
  - "src/AstroLab.Core/TimeSeries/**"
  - "src/AstroLab.Core/Spectroscopy/**"
  - "src/AstroLab.Infrastructure/Fits/**"
  - "src/AstroLab.Infrastructure/Storage/**"
  - "src/AstroLab.Api/Features/Fits/**"
---

# FITS and native-code rules

## Capability model

A FITS file is a dataset of HDUs that can expose **several scientific capabilities at once** (image, spectral,
time-series or table data, WCS). It is never one exclusive type.

- Detection is deterministic, based on inspected metadata, and lives in Core. WCS is detected independently.
- A `TIME` column alone never makes the whole file a time series. The first pixel-bearing HDU is not
  automatically the relevant one. Image suitability rests on real image data and dimensions, table suitability on
  structured table data, spectral suitability on dimensionality plus wavelength/frequency/energy/velocity
  metadata.
- **Gate every analysis on the capability it needs** before processing, and verify it before loading the
  associated data: photometry needs `ImageData`, astrometry `ImageData + WCS`, spectral extraction
  `SpectralData`, time-series `TimeSeriesData`. Reuse existing detection; no per-endpoint heuristics.
- `FitsDatasetKind` may remain where a single primary kind is useful for compatibility, but must not imply
  exclusivity.
- Distinguish absent WCS from invalid WCS, and an unsupported valid projection from malformed data.

## Parsing and bounds

- Header-derived sizes (skip distances, buffer sizes) are validated and bounded before I/O. Malformed metadata
  must not produce negative or nonsensical values.
- `FitsHeaderReader.ReadAllHeadersAsync` returns `fits.header.empty_file` for a staged file with zero HDUs.
- `TimeSeriesTableDescriptor.Resolve` validates `TFORMn` and rejects non-scalar columns (fixed repeat, `P`, `Q`)
  with `fits.data.unsupported_column_shape`. Choosing the HDU and column is pure interpretation and belongs in Core.
- Header parsing and image pixel decoding are managed C#. CFITSIO is used for binary and ASCII table columns, to
  avoid reimplementing `TSCAL`/`TZERO` and variable-length column semantics.

## Native code (Infrastructure only)

- CFITSIO handles, P/Invoke declarations, status codes and marshaling stay behind the Infrastructure adapter.
  Nothing else depends on CFITSIO, so replacing it needs no Core or Api change. Inspect the existing adapter
  before adding a P/Invoke surface.
- **Ownership is explicit and deterministic.** `FitsFileHandle` owns the native `fitsfile*` and `UnmanagedFitsBuffer`
  owns its native memory: both dispose deterministically, guard against double-free, expose spans where safe,
  and avoid copies into managed arrays.
- **Integer marshaling matters.** CFITSIO row and element counts (`ffgcvd`'s `firstrow`, `firstelem`, `nelem`,
  `ffgpxv`'s `nelem`) are C `long long`: marshal as C# `long`. `CLong` is only for the platform-dependent C `long`
  (axis lengths, pixel coordinates). Getting this wrong silently corrupts calls on Windows.
- Ordinary builds must not need a locally installed native library. Tests needing real CFITSIO live apart from
  pure Core tests and skip dynamically when it cannot be loaded.
- The application never depends on a native-library filesystem location (`deployment.md`).

---
paths:
  - "src/AstroLab.Core/**"
  - "src/AstroLab.Infrastructure/**"
  - "src/AstroLab.Api/Features/**"
---

# Scientific correctness and performance

Correctness over apparent sophistication: a scientifically defensible result beats an impressive approximation.

## Scientific results

- **Place it first:** a scientific or domain decision belongs in Core. Do not put a calculation in an endpoint to
  extract it later. Order of work: Core model or algorithm, Core tests, Infrastructure access if needed, Api slice,
  Api tests. State inputs, outputs, units, invariants and required FITS capability up front.
- **Never fabricate** a measurement, uncertainty, metadata value, calibration, confidence or classification.
  Missing metadata stays missing unless there is a documented basis to infer it. If the algorithm cannot derive a
  valid uncertainty, omit the field; never report a hard-coded zero.
- **Surface what exists:** a response exposing a measured or model-derived value carries explicit physical units,
  the propagated uncertainty when an existing Core algorithm computes it, the estimation method when model-derived,
  and the algorithm's own quality indicators. Do not invent statistics just to fill a field.
- Centralise unit conversions. Represent parameters and methods explicitly where needed to interpret or reproduce
  a result. Identical inputs give identical outputs.
- Handle NaN and infinity, saturation, background, noise, insufficient samples, zero or negative denominators and
  physically invalid input deliberately. An intentional skip of invalid values is named and tested, never a silent
  default.
- Consult an authoritative reference when an algorithm depends on a published method or convention, and test the
  convention explicitly. Do not cite a source for behaviour it does not define.
- Do not silently pick an interpretation when the required behaviour is underspecified: ask.
- Preserve and surface available provenance (observation time, instrument, exposure, filter, RA/Dec, pixel scale,
  WCS, wavelengths).
- If the scientific implementation does not exist, return the existing `NotImplemented` (501) result, not a
  placeholder value.

## Performance

- **Measure first.** Find the real hot path and benchmark meaningful alternatives before adding complexity.
  Do not optimise what only looks inefficient.
- Large FITS payloads and pixel buffers: stream, never fully buffer into one `byte[]`, avoid unnecessary copies.
  Pixel buffers stay off the managed heap where practical.
- Hot Core paths (per-pixel, statistics, histograms, scaling, source detection, extraction, repeated coordinate
  transforms) avoid unnecessary allocation, boxing, intermediate collections and repeated temporaries, and may take
  `ReadOnlySpan<T>` or arrays. **Natural result allocations are fine**; there is no blanket zero-allocation rule.
- `unsafe`, `stackalloc`, `NativeMemory`, pooling, SIMD and `ref struct` need a measured benefit, correct
  ownership and tests, and never leak into Core's design.
- Allocation tests protect genuinely hot algorithms only, using `GC.GetAllocatedBytesForCurrentThread()` or a
  benchmark framework, separating harness allocations from the algorithm's.

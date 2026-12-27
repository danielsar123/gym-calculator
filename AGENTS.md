# Gym Calculator agent guide

## Project context

This repository owns the offline data pipeline for RankMyLift, an evidence-based fitness benchmarking and engineering portfolio project. Its companion repository, `gym-ranker`, owns the public application and consumes the generated artifacts. On the user's Windows machine the repositories are siblings under `C:\Users\daned\source\repos`.

Read [README.md](README.md) for commands, [docs/METHODOLOGY.md](docs/METHODOLOGY.md) for the audited calculation methodology and cleaning-policy findings, [docs/DATA-CONTRACT.md](docs/DATA-CONTRACT.md) before changing statistical logic, and [docs/ROADMAP.md](docs/ROADMAP.md) for research-driven priorities.

## Working in the codebase

- `src/DataGenerator/Services/DataGeneratorService.cs` owns CSV ingestion, cohort construction and serialization.
- `src/DataGenerator/Models/LifterRecord.cs` defines the consumed CSV columns. `LifterData.cs` supplies the in-memory representation.
- `src/DataGenerator/Utilities/PercentileCalculator.cs` builds inclusive ECDF arrays and evaluates thresholds. `AgeClassHelper.cs` maps age to canonical cohort keys.
- `src/DataGenerator/Models/` defines the serialized artifact schema. Gym Ranker has corresponding consumer models under `GymRanker.BLL/Models/`.
- `src/Tests/Unit/` uses small fixtures; `ArtifactValidation/` and `PerformanceTests/` require `GYMCALC_PRECOMP_DIR` pointing to generated files.
- The `src/Application` MVC scaffold is independent of the live RankMyLift presentation layer.

## Implementation and verification

- Preserve inclusive step-function percentile semantics, metric-specific sample counts, unit conventions and deterministic cohort keys unless the requested feature explicitly changes them. Use positive measured `BodyweightKg` for normalized weight bands so that the offline cohorts match Gym Ranker's input lookup.
- For artifact schema, filter, age or weight class changes, inspect both repositories and plan compatible producer/consumer updates together. Validate existing artifacts as well as new output where relevant.
- Prefer existing C# models, helpers and offline aggregation patterns. Avoid adding request-time processing of the full CSV to the web application.
- Make source population, inclusion rules, dataset release, licensing and denominator explicit for new metrics. Competition records may include repeat appearances by the same lifter.
- Preserve the original source export filename and transfer `dataset-manifest.json` together with its percentile artifacts. Increment the methodology version when calculation or cleaning semantics change.
- Write repository documentation and website copy in publication-ready language. Keep drafting notes, chat references and model names out of public-facing material.
- Treat missing data and sparse groups explicitly. Validate ties, boundary values, empty groups and cohort consistency when changing calculations.
- Run the relevant unit tests and build. Run artifact/performance tests when the required dataset is available and report any verification gaps accurately.
- Keep source datasets, generated multi-megabyte files, credentials and machine-specific paths out of commits. Use separate staging output when generating data so an existing snapshot can be preserved for comparison.
- Update the data contract for behavioral or schema changes and the roadmap when priorities or implementation status change.

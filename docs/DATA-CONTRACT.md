# Data contract and statistical methodology

## Independent survey reference

The [NHANES grip pipeline](US-FITNESS.md) writes a separate small JSON resource for Gym Ranker. Run `dotnet run --project src/DataGenerator -- grip Data/CDC-US artifacts/grip-v1.json` from the repository root with a fresh destination. The command verifies four source hashes and refuses to overwrite existing output. Review the diagnostic counts and compare the file hash with `GymRanker.BLL/Models/grip-v1.json` in the sibling repository. The web project consumes the reviewed resource via the BLL assembly.

`Version` is `nhanes-grip-2011-14-v1`. `Sources` maps the four original XPT stems to SHA-256 digests. `Groups` contains exactly twelve distinct combinations of `Sex` (F/M) and `Age` (decade lower bound 20 through 70, with 70 open-ended). Each carries an unweighted `Count` and three strictly increasing survey-weighted thresholds `P25`, `Median` and `P75` in combined kg. An exact match reaches the threshold. No intermediate ranks are inferred. The consumer rejects unsupported references and never substitutes an adjacent group. Review and version any new source, calculation or schema with its consumer.

The rest of this contract concerns the independent OpenPowerlifting snapshot.

This document describes the current producer in Gym Calculator and the consumer in Gym Ranker. Review the corresponding source when making changes. The two projects duplicate the artifact model definitions and age-class mapping. See [METHODOLOGY.md](METHODOLOGY.md) for the audited cleaning funnel, metric-specific counts, result interpretation and proposed cohort-assignment refinements.

## Input and population

The generator reads OpenPowerlifting CSV columns `Place`, `Age`, `Sex`, `BodyweightKg`, `Tested`, `Equipment`, `Best3BenchKg`, `Best3SquatKg`, `Best3DeadliftKg`, `Dots` and `Wilks` through `LifterRecord`.

- Included rows have a numeric finishing place of at least 1, parseable numeric age, M/F sex and a finite, positive measured `BodyweightKg`. Age is floored to an integer. The generator logs mutually exclusive first-failure counts for each of the four checks.
- Both the generator and website classify actual bodyweight into the listed IPF-style normalized bands. Each numeric class is an inclusive upper weight limit; the next class begins strictly above the previous limit. `120+` and `84+` mean strictly above 120 kg and 84 kg respectively. The recorded competition `WeightClassKg` is unnecessary for eligibility and cohort assignment. The [methodology](METHODOLOGY.md) records the impact of correcting this earlier mismatch.
- `Tested=Yes` becomes `Tested`. Other values become `Untested` under the current producer rule. Equipment is grouped by its source label plus an aggregate `all` group for each tested status.
- Per-lift curves include only positive values for that lift. Global DOTS and Wilks curves require all three positive lifts and a positive value for the relevant score.
- The observation unit is a retained competition record. There is currently no unique-athlete deduplication, event-date filtering or federation-specific grouping in this pipeline.

## Cohort keys

| Dimension | Keys |
| --- | --- |
| Age class | `5-13`, `14-18`, `19-23`, `24-29`, `30-34`, `35-39`, `40-44`, `45-49`, `50-54`, `55-59`, `60-64`, `65-69`, `70-74`, `75-79`, `80-999` |
| Sex | `M`, `F` |
| Male weight class (kg) | `59`, `66`, `74`, `83`, `93`, `105`, `120`, `120+` |
| Female weight class (kg) | `47`, `52`, `57`, `63`, `69`, `76`, `84`, `84+` |
| Tested group | `Tested`, `Untested` |
| Equipment | Source labels and `all` |

The generated file name replaces the hyphen in the age key with an underscore, for example `precomputed_24_29.json`.

## Schema

```text
PrecomputedAgeClass
  Global[sex] -> GlobalMetrics { Count, Dots, Wilks }
  Sex[sex].WeightClasses[weightClass]
    Tested.Equipment[equipment] -> EquipmentMetrics
    Untested.Equipment[equipment] -> EquipmentMetrics
      EquipmentMetrics { Count, Bench, Squat, Deadlift }
  MetricCurve { Count, Values[], Pcts[] }
```

`GlobalMetrics.Count` and `EquipmentMetrics.Count` are group sizes. The global groups aggregate common base-eligible observations across all measured bodyweight bands and tested/equipment categories. Each non-null `MetricCurve.Count` is the number of contributors to its own metric, including ties. Curves with fewer than two contributors are null. The web app requires a populated curve and a metric count of at least 30 to display a reliable percentile result. Preserve the distinction between an observed percentile of zero and unavailable data.

`Values` and `Pcts` are parallel arrays. The producer rounds positive metric values to two decimal places before grouping, sorts distinct values ascending and stores cumulative percentages on a 0–100 scale. `Pcts` is nondecreasing and ends at 100 for a populated curve. Values are in kilograms for lifts and in score units for DOTS/Wilks.

## Percentiles

The inclusive empirical cumulative distribution is `100 * count(X <= x) / count(X)`. Equal values share a percentile. For observations of 100, 100, 150 and 200 kg, the stored values are `[100, 150, 200]` and percentages are `[50, 75, 100]`. A 125 kg lift maps to 50%, a lift below 100 kg maps to 0% and a lift at or above 200 kg maps to 100%.

The generator's lookup utility rounds its returned percentage to two decimal places. The web consumer returns the stored percentage and handles presentation separately. Its binary search takes the rightmost observed value less than or equal to the query. A future inverse-percentile lookup should find the first observed value with percentage at least the requested target, then account for a user's chosen load increment and verify the achieved percentile against the same curve.

## Integration and refresh

1. Record the original dataset release, source link, filtering rules and generation command for a refresh. Preserve the upstream attribution and applicable reuse terms.
2. Generate into a staging directory and run the unit, artifact and performance checks described in the README.
3. Compare the files, cohort coverage and counts with the previous snapshot. Coordinate schema changes with `gym-ranker/GymRanker.BLL/Models` and `PrecomputedStats.cs`.
4. Point Gym Ranker's `Precomputed:BaseDir` to the validated directory or transfer the complete snapshot, including `dataset-manifest.json`, into `GymRanker.Presentation/Data/Percentiles`. The default age-specific file pattern is `precomputed_{ageClass}.json`.
5. Exercise representative global and specific-lift requests in kg/lb, including sparse cohorts. Gym Ranker caches each loaded age file for the process lifetime, so a deployed refresh needs a process restart or explicit cache refresh strategy.

## Dataset manifest

Each new generation writes `dataset-manifest.json` in the snapshot directory after generating the percentile files. It is published with the age-specific artifacts and records the following fields.

| Field | Meaning |
| --- | --- |
| `ManifestVersion` | Manifest schema version, currently 1. |
| `MethodologyVersion` | Calculation and cleaning policy version, currently 1 for the measured-bodyweight methodology. Increment when statistical behavior changes. |
| `Source` | Original dataset provider. |
| `SourceExportDate`, `SourceRevision` | Export version parsed from the original OpenPowerlifting filename, for example `openpowerlifting-2026-12-26-a3d94123.csv`. Unknown fields are null. |
| `SourceFileName`, `SourceSha256` | Input filename and SHA-256 of the exact CSV processed. |
| `GeneratedAtUtc` | UTC generation timestamp. |
| `RecordsRead`, `RecordsUsed`, `ExcludedRecords` | Input and retained record counts and the sequential exclusion reasons. |
| `ArtifactSha256` | Mapping from each generated percentile filename to its SHA-256. |

The generator hashes the source file before reading its contents, using the same open file stream. The artifact hashes identify the exact JSON files belonging to that snapshot. Manifest validation checks the file inventory, hashes and aggregate record count. Gym Ranker verifies each age-specific file against the manifest before caching it and displays the declared source export date and revision. Snapshot directories from older generations can still be used, with the source version unavailable when no manifest exists.

## Military fitness reference

The independent `military-v1` contract describes five published tests and 13 measurements. It has no dependency on the percentile artifacts or their manifest. The [review and generation guide](MILITARY.md) lists the sources and reuse terms.

- `Version` identifies the schema. `ReviewedUtc` is the date of the source review. The individual test credits and scope carry edition details.
- `Movements` maps each unique `Key` to a display label, unit and protocol. Maximums use `time` in whole seconds or `seconds` for Spanish agility in tenths. Minimums use `hold` in whole seconds, `reps` in integers, or decimal `kg` and `m`.
- Each item in `Tests` carries a country code, label, test name, scope, credit, official source, reuse reference and `Requirements`. All outer groups are required. Any one target in an inner group satisfies that group. Targets reference a movement by key with inclusive decimal `Male` and `Female` limits.
- The generator rejects missing or repeated country codes, invalid source URLs, unknown units, missing protocols, empty groups, unused or undefined movements, repeated keys within a test and nonpositive thresholds. Gym Ranker verifies the SHA-256 digest of the UTF-8 JSON after normalizing line breaks to LF. Review changes in both repositories before updating the digest.

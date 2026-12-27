# RankMyLift data contract

Gym Calculator prepares the powerlifting snapshot and three reference folders for Gym Ranker. Each folder has its own manifest. Keep model definitions and units aligned with Gym Ranker when changing any format. See the [build and generation commands](../README.md#generate-references-locally).

## Competition snapshot

See the [powerlifting methodology](METHODOLOGY.md) for audited cleaning rules, metric counts and limitations.

### Input and population

The generator reads OpenPowerlifting CSV columns `Place`, `Age`, `Sex`, `BodyweightKg`, `Tested`, `Equipment`, `Best3BenchKg`, `Best3SquatKg`, `Best3DeadliftKg`, `Dots` and `Wilks` through `LifterRecord`.

- Included rows have a numeric finishing place of at least 1, parseable numeric age, M/F sex and a finite, positive measured `BodyweightKg`. Age is floored to an integer. The generator logs mutually exclusive first-failure counts for each of the four checks.
- Both the generator and website classify actual bodyweight into the listed IPF-style normalized bands. Each numeric class is an inclusive upper weight limit; the next class begins strictly above the previous limit. `120+` and `84+` mean strictly above 120 kg and 84 kg respectively. The recorded competition `WeightClassKg` is unnecessary for eligibility and cohort assignment. The [methodology](METHODOLOGY.md) records the impact of correcting this earlier mismatch.
- `Tested=Yes` becomes `Tested`. Other values become `Untested` under the current producer rule. Equipment is grouped by its source label plus an aggregate `all` group for each tested status.
- Per-lift curves include only positive values for that lift. Global DOTS and Wilks curves require all three positive lifts and a positive value for the relevant score.
- The observation unit is a retained competition record. There is currently no unique-athlete deduplication, event-date filtering or federation-specific grouping in this pipeline.

### Cohort keys

| Dimension | Keys |
| --- | --- |
| Age class | `5-13`, `14-18`, `19-23`, `24-29`, `30-34`, `35-39`, `40-44`, `45-49`, `50-54`, `55-59`, `60-64`, `65-69`, `70-74`, `75-79`, `80-999` |
| Sex | `M`, `F` |
| Male weight class (kg) | `59`, `66`, `74`, `83`, `93`, `105`, `120`, `120+` |
| Female weight class (kg) | `47`, `52`, `57`, `63`, `69`, `76`, `84`, `84+` |
| Tested group | `Tested`, `Untested` |
| Equipment | Source labels and `all` |

The generated file name replaces the hyphen in the age key with an underscore, for example `precomputed_24_29.json`.

### Schema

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

`Values` and `Pcts` are parallel arrays. The producer rounds positive metric values to two decimal places before grouping, sorts distinct values ascending and stores cumulative percentages on a 0–100 scale. `Pcts` increases at every distinct value and ends at 100. At each step, `Pcts[i] × Count / 100` recovers a whole cumulative count to floating-point precision. Values are in kilograms for lifts and in score units for DOTS/Wilks.

### Percentiles

The inclusive empirical cumulative distribution is `100 * count(X <= x) / count(X)`. Equal values share a percentile. For observations of 100, 100, 150 and 200 kg, the stored values are `[100, 150, 200]` and percentages are `[50, 75, 100]`. A 125 kg lift maps to 50%, a lift below 100 kg maps to 0% and a lift at or above 200 kg maps to 100%.

The generator's lookup utility rounds its returned percentage to two decimal places. The web consumer returns the stored percentage and handles presentation separately. Its binary search takes the rightmost observed value less than or equal to the query. For individual lifts, Gym Ranker's target calculator finds the first observed value at or above the chosen percentile and rounds the load upward to the next available 2.5 kg or 5 lb increment, retaining an exact multiple. It then evaluates the displayed load on the same curve because rounding can cross other observed results.

### Competition validation and refresh

The producer requires the global and sex maps, weight-class and equipment maps, both tested-status groups, and both arrays of each present curve. Validation reconciles global group sizes with the sum of each weight and tested-status combination using only its all-equipment group. Each curve count must lie between two and the group size.

1. Record the original dataset release, source link, filtering rules and generation command for a refresh. Preserve the upstream attribution and applicable reuse terms.
2. Generate into a staging directory and run the unit, artifact and performance checks described in the README.
3. Compare the files, cohort coverage and counts with the previous snapshot. Coordinate schema changes with `gym-ranker/GymRanker.BLL/Models` and `PrecomputedStats.cs`.
4. Point Gym Ranker's `Precomputed:BaseDir` to the validated directory or transfer the complete snapshot, including `dataset-manifest.json`, into `GymRanker.Presentation/Data/Percentiles`. The default age-specific file pattern is `precomputed_{ageClass}.json`.
5. Exercise representative global and specific-lift requests in kg/lb, including sparse cohorts. Gym Ranker caches each loaded age file for the process lifetime, so a deployed refresh needs a process restart or explicit cache refresh strategy.

### Dataset manifest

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

## Reference folders and manifests

The `references` command creates a new directory with the following contents. Use this root for `References__BaseDir` or [transfer the three reviewed folders](../README.md#review-in-gym-ranker) to Gym Ranker's private `GymRanker.Presentation/Data` directory. The competition folder `Percentiles` follows its own contract above.

| Folder and `Dataset` | Files covered by that folder’s `dataset-manifest.json` |
| --- | --- |
| `GripStrength` | `grip-v1.json` |
| `Military` | `military-v1.json` |
| `Repetitions` | `usmc-v1.json`, `norwegian-recruits-v1.json` |

Each manifest contains `SchemaVersion` (integer 1), `Dataset` (the exact folder name) and `ArtifactSha256` (a map from each filename above to the SHA-256 digest of its exact bytes). Preserve the military manifest's Spanish `Credit` and source link when copying or redistributing this adaptation. The [military reuse review](MILITARY.md#reuse-review) gives the required attribution.

A reference refresh must keep the manifest and its files together. Even a line-ending change affects the digest. Hashes detect mismatched files but cannot establish source authenticity. Review source changes separately. To check all four files from the Gym Calculator root, run the following after [generation](../README.md#generate-references-locally).

```powershell
$root = 'artifacts/next/references'
$expected = @{
    GripStrength = @('grip-v1.json')
    Military = @('military-v1.json')
    Repetitions = @('usmc-v1.json', 'norwegian-recruits-v1.json')
}
foreach ($dataset in $expected.Keys) {
    $folder = Join-Path $root $dataset
    $manifest = Get-Content -LiteralPath "$folder/dataset-manifest.json" -Raw -Encoding UTF8 -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
    $names = @($manifest.ArtifactSha256.PSObject.Properties.Name)
    if ($manifest.SchemaVersion -ne 1 -or $manifest.Dataset -cne $dataset -or $names.Count -ne $expected[$dataset].Count) {
        throw "Unexpected manifest for $dataset"
    }
    foreach ($name in $expected[$dataset]) {
        $hash = Get-FileHash -LiteralPath "$folder/$name" -Algorithm SHA256 -ErrorAction Stop
        if ($names -cnotcontains $name -or $hash.Hash -ne $manifest.ArtifactSha256.$name) {
            throw "Unexpected digest for $name"
        }
    }
}
```

## Adult grip reference

The grip manifest also includes `SurveyAdultCount`, the number of adults aged 20+ in both grip files before checking for a usable result. Subtracting the sum of the group counts from this denominator gives the number excluded for missing measurements.

The [NHANES grip pipeline](US-FITNESS.md) writes `GripStrength/grip-v1.json`. The generator verifies four input hashes, reconstructs each combined value and reports unweighted group sizes, design degrees of freedom and a precision diagnostic. Only aggregate values and provenance reach the web application.

`Version` is `nhanes-grip-2011-14-v1`. `Sources` maps the four original XPT stems to SHA-256 digests. `Groups` contains exactly twelve distinct combinations of `Sex` (F/M) and `Age` (decade lower bound 20 through 70, with 70 open-ended). Each carries an unweighted `Count` and three strictly increasing survey-weighted thresholds `P25`, `Median` and `P75` in combined kg. An exact match reaches the threshold. No intermediate ranks are inferred. The consumer rejects unsupported references and never substitutes an adjacent group. Review and version any new source, calculation or schema with its consumer.

Gym Ranker adds the two hands before conversion, using 0.45359237 kg per lb, and rounds the combined result to 0.1 kg with midpoint ties away from zero. This agrees with the precision of the survey thresholds. A missing hand cannot be treated as zero.

## Military fitness reference

The independent `military-v1` contract describes five published tests and 13 measurements. It has no dependency on the percentile artifacts or their manifest. The [review and generation guide](MILITARY.md) lists the sources and reuse terms.

- `Version` identifies the schema. `ReviewedUtc` is the date of the source review. The individual test credits and scope carry edition details.
- `Movements` maps each unique `Key` to a display label, unit and protocol. Maximums use `time` in whole seconds or `seconds` for Spanish agility in tenths. Minimums use `hold` in whole seconds, `reps` in integers, or decimal `kg` and `m`.
- Each item in `Tests` carries a country code, label, test name, scope, credit, official source, reuse reference and `Requirements`. All outer groups are required. Any one target in an inner group satisfies that group. Targets reference a movement by key with inclusive decimal `Male` and `Female` limits.
- The generator and reader check the 13 movement keys and their units. Every limit must be positive and representable on the form. Runs, swimming and holds use whole seconds through 99:59. Repetitions use whole counts through 999, agility uses tenths through 999.9 seconds, and distances and loads use hundredths through 999.99 m or kg.
- The generator rejects missing or repeated country codes, invalid source URLs, missing protocols, empty groups, unused or undefined movements and repeated keys within a test.

## Push-up and pull-up references

The two files in `Repetitions` share one manifest. Each contains a `Version`, a `Source` link, a `Credit` and a `Groups` array. The generator serializes reviewed values from the published table and figure. Gym Ranker applies the scoring or comparison logic at request time. Keep source versions, exceptions, protocols and attribution synchronized with Gym Ranker's `docs/PUSH-PULL.md` and its calculator pages.

### Marine Corps event points

`usmc-v1.json` uses version `usmc-pft-v1`. The reference covers the [Marine Corps Physical Fitness Test, table 2-2](https://www.marines.mil/Portals/1/Publications/MCO%206100.13A%20W%20ADMIN%20CH-5%20%28SECURED%29.pdf?ver=_Cd9D-v4wfAiMrAXq3Y-Mw%3D%3D#page=34). The [Initial Strength Test](MILITARY.md#published-targets) is a separate recruitment standard.

- Each scoring `Table` (M/F) has eight age bands. `Start` and `End` are inclusive, with a null upper end for 51+. Enlisted recruits use the 17–20 band regardless of age. Combat arms Marines use the male table under the [2026 update](https://www.marines.mil/News/Press-Releases/Press-Release-Display/Article/4363803/marine-corps-announces-updated-physical-fitness-standards/).
- `Push` and `Pull` describe two-minute push-ups and untimed pull-ups. `Minimum` and `Maximum` are repetition counts. `Floor` and `Cap` are the corresponding points. Below the minimum, the attempt falls short. At or above the maximum, award the cap. Between these limits interpolate linearly and round midpoint ties upward.
- Only one event counts. Verify both alternatives against the published table after changes. For men aged 21–25, 87 push-ups and 14 pull-ups both earn 70 points, while 15 pull-ups earn 73. These standards have no sample denominator or population percentile.

### Norwegian recruit quartiles

`norwegian-recruits-v1.json` uses version `norwegian-recruits-v1`. Each `Sex` (M/F) has `Push` and `Pull` groups containing `Lower`, `Median` and `Upper` in whole repetitions. Preserve zeros and ties. The women's 2020 vertical pull-up values are 0, 0 and 1. A score of zero therefore matches both lower cutoffs. The study covers selected entrants aged 17–29. Figure 4 does not report counts for each sex, year and event. Avoid assigning exact ranks or general adult norms.

Adapted from Anders Aandstad, [Temporal changes in physical fitness in Norwegian male and female military conscripts between 2006 and 2020](https://pmc.ncbi.nlm.nih.gov/articles/PMC10100210/#sms14238-fig-0004), © 2022 the author, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The export selects published quartiles from panels 4A and 4C for continuous push-ups in 2016 and vertical overhand pull-ups in 2020. Underlying participant files are restricted and are never used here.

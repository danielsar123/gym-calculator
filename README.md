# Gym Calculator | RankMyLift data pipeline

Gym Calculator prepares the offline references used by [RankMyLift](https://rankmylift.com/). [Gym Ranker](https://github.com/danielsar123/gym-ranker) performs the interactive calculations. Keeping survey records and competition rows out of web requests lets each tool use its own population, measurement rules and release history.

## Which calculator uses which data?

| Tool | What the comparison means | Source and output |
| --- | --- | --- |
| Bench, squat, deadlift, DOTS and Wilks | Percentage of matching competition results at or below the entered value. Each metric needs at least 30 observations for display. | [OpenPowerlifting](docs/METHODOLOGY.md) · 15 age partitions and a matching manifest |
| Target lift | First available load at or above a chosen percentile, using the same curve and the selected unit. | Gym Ranker reads the individual-lift curves. No extra export. |
| Grip strength | Combined best reading from each hand compared with weighted quartile thresholds for US adults aged 20+. | [NHANES 2011–14](docs/US-FITNESS.md) · 9,794 measured participants, 12 age and sex groups, `grip-v1.json` |
| Military fitness | Numerical requirements for one defined test in each of five countries. These comparisons cannot determine admission. | [Published standards](docs/MILITARY.md) · 13 measurements, `military-v1.json` |
| Push-ups and pull-ups | US Marine Corps PFT event points or observed Norwegian recruit quartiles, each with its own protocol. | Gym Ranker maintains these rules directly. See its `docs/PUSH-PULL.md`. No raw recruit data or additional export. |

## Architecture

```mermaid
flowchart LR
    subgraph Offline["Gym Calculator"]
        CSV["Competition CSV"] --> ECDF["Filter, group and compute inclusive ECDFs"]
        ECDF --> Files["Age files + checksummed manifest"]
        XPT["Four CDC files"] --> Grip["Survey weighting and precision checks"]
        Rules["Reviewed fitness limits"] --> Military["Protocol and target validation"]
    end
    subgraph Web["Gym Ranker"]
        Files --> Cache["Private snapshot and age cache"]
        Cache --> Power["Percentiles and lift targets"]
        Grip --> Resources["Embedded JSON references"]
        Military --> Resources
        Resources --> Tools["Grip and military comparisons"]
        Tables["Published points and recruit cutoffs"] --> Reps["Push-ups and pull-ups"]
    end
```

The [data contract](docs/DATA-CONTRACT.md) defines the keys, counts, units and compatibility checks. The competition snapshot is versioned independently of the small embedded resources. Never place source data, large snapshots or participant identifiers in a public web directory or commit them to Git.

| Path | Responsibility |
| --- | --- |
| `src/DataGenerator/Program.cs` | Dispatches independent commands. |
| `src/DataGenerator/Services`, `Models` and `Utilities` | Competition CSV ingestion, cohort assignment, statistical calculations and manifest. |
| `src/DataGenerator/Survey` | Restricted SAS transport reader, source hash checks, survey design and grip cutoffs. |
| `src/DataGenerator/Military` | Versioned fitness requirements, source attribution and validation. |
| `src/Tests` | Unit, artifact and performance tests using xUnit. |
| `src/Application` | Separate MVC scaffold. The active website lives in Gym Ranker. |

## Build and verify

From the repository root, use the .NET 10 SDK. Unit tests use synthetic inputs and need no source files.

```powershell
dotnet restore GymCalculator.sln
dotnet build GymCalculator.sln -c Release --no-restore
dotnet test GymCalculator.sln -c Release --no-build --filter 'Category=Unit'
```

To include artifact and performance tests, point `GYMCALC_PRECOMP_DIR` at a complete competition snapshot. For sibling checkouts with the default local snapshot, run the following.

```powershell
$env:GYMCALC_PRECOMP_DIR = (Resolve-Path ../gym-ranker/GymRanker.Presentation/Data/Percentiles).Path
dotnet test GymCalculator.sln -c Release --no-build
```

The tests check file hashes and manifest totals, group sizes, metric-specific denominators and ECDF invariants. The performance test takes the median of three deserializations per file. The default budget is 1,500 ms per file, configurable through `GYMCALC_PERF_MAX_MS_PER_FILE`.

## Generate references locally

Run each command independently with a fresh destination. The survey and military commands reject existing files. The competition command can overwrite existing partitions, so always use a new directory. The examples assume the reviewed inputs are already available locally.

```powershell
dotnet run --project src/DataGenerator -c Release --no-build -- --input 'C:\data\openpowerlifting-2026-12-26-a3d94123.csv' --output artifacts/next/percentiles
dotnet run --project src/DataGenerator -c Release --no-build -- grip Data/CDC-US artifacts/next/grip-v1.json
dotnet run --project src/DataGenerator -c Release --no-build -- military artifacts/next/military-v1.json
```

- **Powerlifting.** Preserve the original export filename. Named arguments override `DataGenerator:InputCsvPath` and `DataGenerator:OutputDirectory` in the working directory's `appsettings.json`. Run the full suite against the generated folder before using it locally in Gym Ranker.
- **Grip.** Place the original `DEMO_G.xpt`, `DEMO_H.xpt`, `MGX_G.xpt` and `MGX_H.xpt` files in the ignored survey folder. Check the cycle counts and every weighted threshold against the [survey evidence](docs/US-FITNESS.md). The original source materials are freely available through CDC/NCHS. This independent analysis and its links imply no endorsement by CDC, ATSDR, HHS or the US government.
- **Military.** Check the applicable role, test stage and intake before changing any limit. The [source review](docs/MILITARY.md) covers reuse conditions and edition-specific corrections.
- **Consumer verification.** [Compare the two small outputs](docs/DATA-CONTRACT.md#comparing-the-embedded-resources) with the reviewed resources in `GymRanker.BLL/Models`. Review any change to the thresholds, grouping, credits and checksum before replacing them. Rebuild and run Gym Ranker's tests whenever an embedded resource changes.

## Competition snapshot and performance

| Audited OpenPowerlifting snapshot | Result |
| --- | ---: |
| Source competition records | 4,109,267 |
| Eligible competition records | 2,489,142 (60.57%) |
| Excluded competition records | 1,620,125 |
| Raw input CSV | 838.30 MB |
| Serialized snapshot, including manifest | 86.34 MB |
| Age-specific percentile files | 15 |
| Local generation time | 9.4 seconds |

These figures refer to the export dated December 26, 2026, revision [`a3d94123`](https://gitlab.com/openpowerlifting/opl-data/-/commit/a3d94123). Generation time is the measured local execution of the .NET 10 Debug generator, including source hashing, ingestion, aggregation and serialization. Downloading, compilation and validation tests are outside that measurement.

The output is approximately 89.7% smaller than the original CSV by file size. It contains cumulative distribution breakpoints, metric-specific sample counts and metadata for serving percentile queries.

| Operation | Complexity |
| --- | --- |
| Stream and bucket `N` source records | O(N) expected dictionary insertion cost, plus source file hashing |
| Construct one ECDF with `M` observations and `U` distinct values | O(M + U log U) expected grouping and sorting cost |
| Store one metric curve | O(U) |
| Query one cached curve in Gym Ranker | O(log U) |

The CSV is read sequentially. Accepted row models are retained in memory until cohort aggregation, with additional transient memory for groups and output arrays. Individual observations can contribute to multiple applicable curves, such as both an equipment-specific curve and an all-equipment curve. The total preprocessing cost therefore reflects all generated distributions. Separating this workload from the online application keeps source processing out of the web request path.

See the [powerlifting methodology](docs/METHODOLOGY.md) for audited filtering rules and the [roadmap](docs/ROADMAP.md) for open research. The [OpenPowerlifting Data Service](https://openpowerlifting.gitlab.io/opl-csv/introduction.html) dedicates competition data to the public domain to the extent permitted by law and encourages attribution.

# Gym Calculator | RankMyLift data pipeline

Gym Calculator is the offline statistical processing engine behind [RankMyLift](https://rankmylift.com/), a fitness benchmarking application. It ingests millions of OpenPowerlifting competition records, standardizes comparison cohorts and materializes empirical percentile distributions as versioned JSON artifacts for the [Gym Ranker](https://github.com/danielsar123/gym-ranker) web application.

[RankMyLift](https://rankmylift.com/) · [Public methodology](https://rankmylift.com/methodology) · [Web application repository](https://github.com/danielsar123/gym-ranker)

## Pipeline at a glance

| Audited OpenPowerlifting snapshot | Result |
| --- | ---: |
| Source competition records | 4,109,267 |
| Eligible competition records | 2,489,142 (60.57%) |
| Excluded competition records | 1,620,125 |
| Raw input CSV | 838.30 MB |
| Serialized snapshot, including manifest | 86.34 MB |
| Age-specific percentile files | 15 |
| Local generation time | 9.4 seconds |
| Automated test cases | 31 passing |

These figures refer to the export dated December 26, 2026, revision [`a3d94123`](https://gitlab.com/openpowerlifting/opl-data/-/commit/a3d94123). Generation time is the measured local execution of the .NET 10 Debug generator, including source hashing, ingestion, aggregation and serialization. Downloading, compilation and validation tests are outside that measurement.

The output is approximately 89.7% smaller than the original CSV by file size. It contains cumulative distribution breakpoints, metric-specific sample counts and metadata for serving percentile queries.

## High-level system design

The architecture separates the statistical workload from the interactive application. Gym Calculator runs as a .NET console application to produce reusable read models. Gym Ranker loads those models by age group and uses logarithmic-time percentile lookups for online requests.

```mermaid
flowchart TB
    subgraph OFFLINE["Gym Calculator · offline processing"]
        direction LR
        SOURCE["OpenPowerlifting export"] --> GENERATOR["Data generator"]
        GENERATOR --> SNAPSHOT["Age-partitioned JSON and manifest"]
        SNAPSHOT --> VALIDATE["Artifact and performance validation"]
    end
    subgraph ONLINE["Gym Ranker · online serving"]
        direction LR
        FILES["Private snapshot directory"] --> CACHE["Age-partition cache"]
        CACHE --> LOOKUP["ECDF lookup engine"]
        LOOKUP --> WEB["ASP.NET Core MVC and Chart.js"]
    end
    VALIDATE -->|"Complete validated snapshot"| FILES
    WEB --> USER["RankMyLift user"]
```

The integration boundary is a documented [artifact contract](docs/DATA-CONTRACT.md). A source refresh can be processed independently of the web application. A validated snapshot is transferred as a complete release, and the web service loads the corresponding manifest and distribution files.

## Precomputation flow

```mermaid
flowchart TD
    INPUT["Read source filename and SHA-256 hash"] --> CSV["Stream CSV with CsvHelper"]
    CSV --> PLACE{"Positive numeric place?"}
    PLACE -->|"Yes"| AGE{"Numeric age?"}
    AGE -->|"Yes"| SEX{"Supported competition sex?"}
    SEX -->|"Yes"| WEIGHT{"Positive measured bodyweight?"}
    PLACE -->|"No"| EXCLUDED["Record first failed rule"]
    AGE -->|"No"| EXCLUDED
    SEX -->|"No"| EXCLUDED
    WEIGHT -->|"No"| EXCLUDED
    WEIGHT -->|"Yes"| BUCKET["Normalize and bucket eligible LifterData"]
    BUCKET --> SPECIFIC["Age → sex → weight → tested → equipment"]
    BUCKET --> GLOBAL["Age → sex · three successful lifts"]
    SPECIFIC --> VALID["Select positive metric observations"]
    GLOBAL --> VALID
    VALID --> GROUP["Round values, group ties and sort breakpoints"]
    GROUP --> ECDF["Calculate cumulative frequency / metric sample size"]
    ECDF --> SERIALIZE["Serialize each age partition and hash the output"]
    EXCLUDED --> MANIFEST["Write manifest with counts and checksums"]
    SERIALIZE --> MANIFEST
    MANIFEST --> VERIFY["Run artifact schema, integrity and performance tests"]
```

### Record eligibility and normalization

The generator streams source rows through four sequential base eligibility checks. Each excluded record is attributed to its first failed criterion.

| Rule | Records excluded |
| --- | ---: |
| Positive numerical competition placement | 287,152 |
| Recorded numeric age | 1,325,062 |
| Supported male or female competition category | 179 |
| Positive measured competition bodyweight | 7,732 |
| **Total excluded** | **1,620,125** |

Accepted rows are converted into compact `LifterData` objects and accumulated in nested cohort dictionaries. Age is rounded down to a whole year, and measured bodyweight is mapped to standardized, upper-inclusive bands that match Gym Ranker's classification rules. `Tested=Yes` identifies the tested group, and each equipment group also contributes to its corresponding all-equipment aggregate.

The base population is further filtered per metric. Bench, squat and deadlift use positive best successful lifts from the first three attempts. Wilks and DOTS require three positive lifts and the corresponding positive score published by OpenPowerlifting. Each valid competition record has equal observation weight, and repeated competition appearances by an athlete contribute separate records.

## Low-level system design

### Generator components

```mermaid
classDiagram
    direction LR
    DataGeneratorService ..> LifterRecord : maps CSV columns
    DataGeneratorService ..> LifterData : creates
    DataGeneratorService ..> AgeClassHelper : normalizes age
    DataGeneratorService ..> Bucket : groups records
    Bucket "1" o-- "*" LifterData : tested / untested
    DataGeneratorService ..> PercentileCalculator : builds ECDF
    DataGeneratorService ..> PrecomputedAgeClass : serializes
    PrecomputedAgeClass o-- GlobalMetrics
    PrecomputedAgeClass o-- SexNode
    SexNode o-- WeightClassMetrics
    WeightClassMetrics o-- TestGroupMetrics
    TestGroupMetrics o-- EquipmentMetrics
    GlobalMetrics o-- MetricCurve
    EquipmentMetrics o-- MetricCurve
    DataGeneratorService ..> DatasetManifest : records provenance
```

| Component | Responsibility |
| --- | --- |
| `Program` | Resolves input/output configuration and invokes the generator. |
| `DataGeneratorService` | Hashes input, streams and filters rows, constructs cohorts, builds metric curves and writes a complete snapshot. |
| `LifterRecord` | Maps OpenPowerlifting CSV columns using CsvHelper attributes. |
| `LifterData` and `Bucket` | Hold the retained competition metrics and tested-status collections for each cohort. |
| `AgeClassHelper` | Produces the canonical age-group keys used in both repositories. |
| `PercentileCalculator` | Builds distinct observation values and inclusive cumulative percentages. |
| `PrecomputedAgeClass` | Represents the serialized age partition containing global and individual-lift distributions. |
| `DatasetManifest` | Carries version information, source hash, generation time, exclusion counts and output artifact hashes. |

### ECDF construction algorithm

For each metric and comparison population, the generator performs the following operations.

1. Select positive metric observations and round values to two decimal places.
2. Group identical values and retain their full frequencies.
3. Sort the `U` distinct metric values in ascending order.
4. Calculate each cumulative frequency as a percentage of the `M` valid metric observations.
5. Serialize the parallel value and percentile arrays with `Count = M`.

```text
ECDF(x) = 100 × count(observations ≤ x) / M
```

For example, `[100, 100, 150, 200]` kg produces the following distribution.

```json
{
  "Count": 4,
  "Values": [100, 150, 200],
  "Pcts": [50, 75, 100]
}
```

Equal lifts share a percentile breakpoint. A subsequent lookup of 125 kg yields 50% because the largest observed value at or below 125 is 100 kg. Gym Ranker uses the same inclusive step-function semantics through binary search.

### Complexity and resource usage

| Operation | Complexity |
| --- | --- |
| Stream and bucket `N` source records | O(N) expected dictionary insertion cost, plus source file hashing |
| Construct one ECDF with `M` observations and `U` distinct values | O(M + U log U) expected grouping and sorting cost |
| Store one metric curve | O(U) |
| Query one cached curve in Gym Ranker | O(log U) |

The CSV is read sequentially. Accepted row models are retained in memory until cohort aggregation, with additional transient memory for groups and output arrays. Individual observations can contribute to multiple applicable curves, such as both an equipment-specific curve and an all-equipment curve. The total preprocessing cost therefore reflects all generated distributions. Separating this workload from the online application keeps source processing out of the web request path.

## Artifact architecture and provenance

Each age partition contains a global score tree and a specific-lift tree.

```text
2026-12-26-a3d94123/
├── precomputed_5_13.json
├── precomputed_14_18.json
├── precomputed_19_23.json
├── ...
├── precomputed_80_999.json
└── dataset-manifest.json

PrecomputedAgeClass
├── Global[sex] → GlobalMetrics { Count, Dots, Wilks }
└── Sex[sex].WeightClasses[weightClass]
    ├── Tested.Equipment[equipment] → EquipmentMetrics
    └── Untested.Equipment[equipment] → EquipmentMetrics

EquipmentMetrics = { Count, Bench, Squat, Deadlift }
MetricCurve = { Count, Values[], Pcts[] }
```

Curves containing fewer than two valid observations are serialized as null. The consumer applies its own 30-observation display requirement for usable comparison groups. Metric counts are calculated separately from group counts so that missing lifts and missing scores cannot distort percentile denominators.

### Dataset manifest

`dataset-manifest.json` binds the output files to the exact input snapshot. It contains the source export date, revision and filename, source CSV SHA-256, generation timestamp, manifest and methodology versions, records read and retained, sequential exclusion counts and SHA-256 of each percentile artifact. The manifest is written after the age-specific files have been generated. Gym Ranker loads the metadata and validates each file against its expected checksum before using it.

## Engineering quality and validation

| Test category | Coverage |
| --- | --- |
| Unit | Inclusive ECDF behavior, tied values, empty distributions, metric-specific counts, weight-band boundaries, invalid bodyweights and source-version metadata. |
| Artifact | Model deserialization, allowed cohort keys, monotonic cumulative percentages, sorted unique observations, curve count invariants, file inventory and SHA-256 verification. |
| Performance | Median-of-three JSON deserialization measurement for each age partition with a configurable per-file time budget. |

The full suite passes 31 test cases against the December 2026 versioned snapshot. An independent source audit also checked the counts of 2,692 individual-lift cohort entries and 30 global age/sex groups.

## Technology and repository layout

| Area | Technology |
| --- | --- |
| Processing | C#, .NET 10, CsvHelper |
| Aggregation | Dictionary-based cohort buckets, LINQ grouping and sorting, inclusive ECDF |
| Serialization and integrity | `System.Text.Json`, SHA-256, versioned JSON |
| Verification | xUnit, FluentAssertions, artifact and runtime performance tests |

```text
src/
├── DataGenerator/
│   ├── Program.cs
│   ├── Services/           Ingestion and precomputation orchestration
│   ├── Models/             Source rows, cohorts, curves and manifest
│   └── Utilities/          Age normalization and percentile mathematics
├── Tests/
│   ├── Unit/               Deterministic synthetic input tests
│   ├── ArtifactValidation/ Schema, count and integrity tests
│   └── PerformanceTests/   Deserialization performance budget
└── Application/            MVC application scaffold
docs/                      Methodology, artifact contract and roadmap
```

`src/DataGenerator` and `src/Tests` implement the statistical pipeline. RankMyLift's deployed web application lives in the companion Gym Ranker repository.

## Running the pipeline

Use a .NET SDK capable of targeting `net10.0`. From the repository root, restore, build and run the unit tests.

```powershell
dotnet restore GymCalculator.sln
dotnet build GymCalculator.sln
dotnet test src/Tests/GymCalculator.Tests.csproj --filter 'Category=Unit'
```

Download the complete powerlifting CSV from the [OpenPowerlifting Data Service](https://openpowerlifting.gitlab.io/opl-csv/bulk-csv.html). Preserve the original dated and revisioned filename to retain its source version metadata.

```powershell
dotnet run --project src/DataGenerator/GymCalculator.DataGenerator.csproj -- --input 'C:\data\openpowerlifting-2026-12-26-a3d94123.csv' --output 'C:\data\percentiles\2026-12-26-a3d94123'
```

`DataGenerator:InputCsvPath` and `DataGenerator:OutputDirectory` can also be configured in `appsettings.json` in the generator's working directory. CLI arguments take precedence.

Validate the generated snapshot before transferring it to Gym Ranker.

```powershell
$env:GYMCALC_PRECOMP_DIR = 'C:\data\percentiles\2026-12-26-a3d94123'
dotnet test src/Tests/GymCalculator.Tests.csproj --filter 'Category=Artifact'
dotnet test src/Tests/GymCalculator.Tests.csproj --filter 'Category=Performance'
```

The default performance budget is 1,500 ms for the median deserialization time per file, configurable via `GYMCALC_PERF_MAX_MS_PER_FILE`. When the snapshot directory is configured, the entire suite can run with `dotnet test src/Tests/GymCalculator.Tests.csproj`.

Deploy the age-specific JSON files and matching manifest as a complete snapshot to Gym Ranker's configured `Precomputed:BaseDir` or default `Data/Percentiles` directory. Restart the application and verify the displayed dataset revision and representative calculations. Source CSVs and generated snapshots remain separate from version control.

## Documentation and attribution

- [Calculation methodology](docs/METHODOLOGY.md) – audited record cleaning, ECDF methodology and comparison populations.
- [Data contract](docs/DATA-CONTRACT.md) – schema, cohort keys, version metadata and consumer compatibility.
- [Data pipeline roadmap](docs/ROADMAP.md) – planned benchmark datasets and statistical capabilities.
- [RankMyLift web application](https://github.com/danielsar123/gym-ranker) – online system design and runtime request flow.

The source competition data is provided by the [OpenPowerlifting project](https://www.openpowerlifting.org/). The [OpenPowerlifting Data Service](https://openpowerlifting.gitlab.io/opl-csv/bulk-csv.html) publishes data releases and field documentation.

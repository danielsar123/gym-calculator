# Powerlifting calculation methodology

This audit covers the corrected December 2026 OpenPowerlifting snapshot. The [data contract](DATA-CONTRACT.md) describes how the competition files fit alongside the separate [US survey](US-FITNESS.md), [military](MILITARY.md) and [repetition](DATA-CONTRACT.md#push-up-and-pull-up-references) references.

## 1. Source and scope

RankMyLift uses the full [OpenPowerlifting data distribution](https://openpowerlifting.gitlab.io/opl-csv/bulk-csv.html). The source contains published meet results from powerlifting federations. The meaning of fields, measurement units and event categories follows the [upstream CSV documentation](https://gitlab.com/openpowerlifting/opl-data/blob/main/docs/data-readme.md).

The [OpenPowerlifting licensing statement](https://openpowerlifting.gitlab.io/opl-csv/introduction.html) dedicates competition data to the public domain to the extent permitted by law. Commercial reuse of the data is consistent with that dedication. RankMyLift credits the project. Its software has separate [licensing terms](https://openpowerlifting.gitlab.io/opl-csv/source-code.html).

Each eligible competition result carries equal weight. An athlete appearing in several meets or divisions can contribute multiple records. Consequently, the percentiles describe the distribution of eligible meet results rather than the distribution of unique athletes or the general population. The current generator applies no athlete deduplication, date cutoff, federation restriction, survey weight or explicit sanction-status filter.

### Audited dataset snapshot

| Item | Value |
| --- | --- |
| Source revision | `a3d94123` |
| Published listing date | December 25, 2026 |
| Export date in archive | December 26, 2026 |
| Generated snapshot | `2026-12-26-a3d94123-bodyweight-versioned` |
| Methodology version | 1 |
| CSV | `openpowerlifting-2026-12-26-a3d94123.csv` |
| CSV SHA-256 | `BEB2F434BE5916256C2E15BE9FF8796654B3A20A2586C343491FBF120C0E5F5E` |
| Competition records (excluding header) | 4,109,267 |
| Eligible records after base cleaning | 2,489,142 |
| Distinct source lifter names among eligible records | 603,472 |
| Earliest/latest eligible meet dates | September 5, 1964 – December 20, 2026 |
| Generated artifact files | 15 (86,339,228 bytes) |

The snapshot audit independently applied the generator's sequential eligibility rules to the CSV and checked all 2,692 individual-lift cohort entries and 30 global groups in the generated artifacts. Counts and suppression of sparse curves matched the independently calculated expectations. Gym Ranker also successfully loaded the corrected snapshot in a local run, and its specific-lift results at male 120/120.01 kg and female 84/84.01 kg, plus a global DOTS result, matched independently calculated percentiles and sample counts. The versioned generation has identical percentile files, with source and artifact hashes recorded in `dataset-manifest.json`. These figures describe this particular snapshot and should be updated whenever the dataset or cleaning logic changes.

To reproduce this generation, use the source CSV above and the current `DataGeneratorService.GeneratePerAgeWithPercentiles` implementation. For example, from the Gym Calculator repository root:

```powershell
dotnet run --project src/DataGenerator/GymCalculator.DataGenerator.csproj -- --input '<path-to-source-csv>' --output '<new-snapshot-directory>'
```

## 2. Base record cleaning

The current generator evaluates the following checks in order. A rejected row is assigned to its first failing criterion.

| Step | Eligibility rule | Records removed | Remaining |
| --- | --- | ---: | ---: |
| Source | All CSV competition rows | — | 4,109,267 |
| 1. Finishing place | `Place` must parse as a positive integer. | 287,152 | 3,822,115 |
| 2. Age | `Age` must parse as a number. | 1,325,062 | 2,497,053 |
| 3. Competition sex category | `Sex` must be `M` or `F`. | 179 | 2,496,874 |
| 4. Measured bodyweight | `BodyweightKg` must parse as a finite, positive decimal value in kilograms. | 7,732 | 2,489,142 |
| Total | | 1,620,125 (39.43%) | 2,489,142 (60.57%) |

The first step removed 248,749 disqualifications (`DQ`), 1,916 doping disqualifications (`DD`), 22,108 no-shows (`NS`) and 14,379 guest entries (`G`). Guest entries can represent successful competitive performances but are excluded by the positive-placement policy. All 179 exclusions at step 3 were in the source's `Mx` competition category, which currently has no supported comparison cohort.

Missing or unparseable ages cause the largest loss after filtration by placement. The generator does not infer missing age from `AgeClass`, `BirthYearClass` or `Division`. Of records excluded at the age step, 340,838 have an upstream `AgeClass` value. The measured-bodyweight filter applies to the common base population for both individual lifts and global scores. A recorded competition class is unnecessary when measured bodyweight is valid.

### Cohort normalization

- **Age.** The numeric age is floored to a whole year and placed in the fixed age groups `5–13`, `14–18`, `19–23`, `24–29`, `30–34`, `35–39`, `40–44`, `45–49`, `50–54`, `55–59`, `60–64`, `65–69`, `70–74`, `75–79` and `80+`. In the upstream data an age ending in `.5` indicates uncertainty between two adjacent ages. The current flooring convention selects the lower of the two. Of retained records, 1,085,166 (43.60%) have an approximate age and 200,203 (8.04%) could belong to a different bucket depending on the true age.
- **Sex.** The source competition category maps to the male or female comparison cohort. No other category is inferred.
- **Weight class.** The generator maps the athlete's measured competition `BodyweightKg` to the same upper-inclusive limits used for a RankMyLift user's bodyweight. Male limits are 59, 66, 74, 83, 93, 105, 120 and 120+ kg. Female limits are 47, 52, 57, 63, 69, 76, 84 and 84+ kg. The source's official competition-class label is independent of these standardized bands. For example, a 90 kg male belongs to the `93` group (above 83 kg through 93 kg), exactly 120 kg belongs to `120`, and 120.01 kg belongs to `120+`. The female `84+` group begins strictly above 84 kg. See section 6 for the audited effect of this correction.
- **Drug-tested category.** The source marks results that count as drug-tested using `Tested=Yes`. These 1,800,171 retained records are in the tested group. The remaining 688,971 have a blank source field and enter the untested group. This field identifies the competition category and cannot establish an individual athlete's doping status or whether an individual test took place.
- **Equipment.** The source equipment category specifies what equipment the event permitted. Each tested-status cohort has an `all` curve and additional curves by source category. All equipment includes Raw, Wraps, Single-ply, Multi-ply, Unlimited and Straps where available. The separate public equipment options currently cover Raw, Single-ply and Multi-ply.

## 3. Metric-specific record cleaning

The base eligible population is further restricted separately for each metric. Missing and nonpositive lift or score values are excluded from that metric's distribution and denominator. The generator uses the source `Best3` fields, which represent the best successful result among the first three competition attempts. Fourth attempts are excluded from those fields.

| Metric | Eligible source observations before suppressing sparse curves | Observations represented in generated curves across disjoint base cohorts |
| --- | ---: | ---: |
| Bench press (`Best3BenchKg > 0`) | 2,286,704 | 2,286,703 |
| Squat (`Best3SquatKg > 0`) | 1,622,687 | 1,622,684 |
| Deadlift (`Best3DeadliftKg > 0`) | 1,844,621 | 1,844,621 |
| DOTS (three successful lifts and `Dots > 0`) | 1,606,540 | 1,606,540 |
| Wilks (three successful lifts and `Wilks > 0`) | 1,606,540 | 1,606,540 |

The distinction between eligible observations and represented observations reflects suppression of a curve when its cohort has fewer than two valid observations. The individual-lift artifact counts above are summed across age, sex, weight class and tested-status groups using the `all` equipment curve once per group. Equipment-specific curves overlap that aggregate and are omitted from these sums.

### Individual lift comparison

Bench, squat and deadlift each use a separate empirical distribution within the selected age, sex, normalized weight class, tested status and equipment cohort. A record from a single-lift event can contribute to the corresponding metric. A full-power competition record can contribute to all three individual metrics if each lift has a positive value.

### DOTS and Wilks comparison

Global score curves compare records within the same age group and sex, across bodyweight bands, tested statuses and equipment categories. They inherit the common base record cleaning, including the positive measured-bodyweight requirement. A score is eligible only when the row contains three positive `Best3` lifts and a positive value for that particular score. The score comes directly from OpenPowerlifting's precomputed column. The current generator does not recompute either coefficient from bodyweight and total.

In the audited snapshot, 1,606,540 base-eligible records have all three successful lifts, and each has a positive DOTS and Wilks score. Each global score curve population totals 1,606,540 records across all ages and sexes. Every retained record with three positive lifts has `Event=SBD` in this snapshot, although that field is not an explicit condition in the current generator.

## 4. Percentile calculation

RankMyLift uses an inclusive empirical cumulative distribution function (ECDF). For a submitted value `x` and a valid comparison group containing `N` observations, its percentile is

`Percentile(x) = 100 × count(observation <= x) / N`

Each observation contributes equally. Equal values are grouped with their full frequency, and observations equal to the user's value are included in the numerator.

For example, consider a comparison group with 100, 100, 150 and 200 kg bench presses.

| Submitted bench | Observations at or below | Percentile |
| --- | ---: | ---: |
| 90 kg | 0 of 4 | 0% |
| 100 kg | 2 of 4 | 50% |
| 125 kg | 2 of 4 | 50% |
| 150 kg | 3 of 4 | 75% |
| 200 kg | 4 of 4 | 100% |

A 75th percentile means that 75% of eligible results in the comparison group are equal to or below the submitted result. The empirical distribution advances in steps between observed values. A submitted value below its observed minimum has a percentile of zero, while a value at or above its observed maximum has a percentile of 100.

### Precomputation, precision and lookup

1. Filter the metric's observations to positive values and round each to two decimal places using .NET's default midpoint rounding convention.
2. Group equal values and count their occurrences. Sort the distinct values in ascending order.
3. For each distinct value, divide the cumulative frequency by the total metric sample size and multiply by 100. Store the result without percentage rounding in the parallel `Values` and `Pcts` arrays.
4. At request time, use binary search to locate the rightmost stored value less than or equal to the user's input. Return the corresponding cumulative percentage.
5. Convert submitted pounds to kilograms using `2.20462 lb/kg` before lookup. Global scores use their original point units. The current result page rounds the ordinal percentile to a whole number for display and passes the unrounded percentage to the chart.

### Loadable targets

For individual lifts, Gym Ranker uses the same qualifying group to find the smallest recorded lift reaching the requested rank. The calculator rounds that load up to a multiple of 2.5 kg or 5 lb, then looks up the achieved percentile again. A tie or several breakpoints within one increment can produce a higher result than the original goal. The target describes the historical curve and makes no prediction about future performance.

## 5. Sample sizes and interpretation

The artifact generator omits any curve with fewer than two metric observations. RankMyLift displays a result only if the selected curve contains values and at least 30 observations. The displayed sample count is specific to the selected metric and cohort, including tied values. The 30-record threshold is a product rule for sparse groups, and precision depends on sample size, representativeness and repeat observations. For instance, the empirical percentile step size is at least about 3.33 percentage points in a group of 30 observations.

The data reflects results reported in competitions over several decades and from different federations, equipment rules and competition standards. Selection into competitions, repeated appearances, missing age or class information, and historical coverage can influence the distribution. Percentiles describe relative standing within a defined observed comparison group. They do not estimate the probability of achieving a lift, individual ability or overall fitness. Users' gym lifts may have been performed under different technical standards.

## 6. Weight-class correction and remaining cleaning decisions

The previous and corrected generations use the same December 26, 2026 source CSV. The revised generator now has a consistent, measured-bodyweight cohort assignment. The other cleaning decisions below remain future work.

### Implemented measured-bodyweight correction

OpenPowerlifting defines `WeightClassKg` as the competition's maximum or minimum weight-class boundary and `BodyweightKg` as the measured athlete bodyweight. The previous generator stripped the plus sign and assigned the numeric competition-class boundary to an upper-bound bin, which could disagree with RankMyLift's measured-bodyweight selection. The revised generator assigns each positive decimal measured bodyweight to the same thresholds used by the web application.

- Of the 2,459,195 competition records eligible under both versions, 382,997 (15.57%) move to a different bodyweight band.
- The previous generator assigned 34,807 male `120+` records to `120` and 28,253 female `84+` records to `84` by discarding the source class's lower-bound marker. The corrected generation uses each athlete's measured bodyweight, so the super-heavyweight groups are now defined strictly above the highest cutoffs.
- 29,947 records previously excluded for missing or invalid recorded weight class become eligible with a valid bodyweight. 6,256 previously eligible records are excluded for missing or invalid measured bodyweight. The net increase is 23,691 base-eligible competition results.

| Aggregate population | Previous recorded-class generation | Corrected measured-bodyweight generation |
| --- | ---: | ---: |
| Base eligible records | 2,465,451 | 2,489,142 |
| Male 120 kg band | 244,399 | 227,779 |
| Male 120+ kg band | 182,179 | 160,147 |
| Female 84 kg band | 104,097 | 71,219 |
| Female 84+ kg band | 73,787 | 99,189 |
| Eligible DOTS records | 1,589,394 | 1,606,540 |
| Eligible Wilks records | 1,589,394 | 1,606,540 |

The common positive-bodyweight eligibility rule also increases the population of both global score distributions by 17,146 records. Their age/sex grouping and score-specific requirements continue to apply. The 15 file names, cohort keys and JSON schema retain compatibility with the Gym Ranker reader. The corrected snapshot is stored separately from the previous generation for comparison and should be deployed with its matching methodology.

### Make age, validity and competition scope explicit

- The current base filter accepts 11 retained records below age 5 and one above age 100. Define and validate supported age bounds in a future cleaning revision. The current website accepts input ages 8–100, while its distribution bands include younger observations within their published ranges.
- Keep the lower-age assignment for approximate ages as a documented, deterministic convention unless a revised age-quality policy is selected. Quantify the sensitivity of cohort counts to `.5` values straddling an age boundary before introducing alternative assignments or age-class fallbacks.
- The corrected dataset includes 8,546 retained unsanctioned records. Decide whether future comparisons should include them, and document the resulting population. OpenPowerlifting itself excludes unsanctioned results from its rankings and records.
- The current positive-place rule excludes guests even when their recorded lifts succeeded. Evaluate any expansion of this placement policy with a clear revised definition and count changes.
- Keep event-specific lift eligibility, the three-successful-lift requirement for global scores, and metric-specific denominators. Record explicit `Event=SBD` eligibility if adopted for global score comparisons in a later version.

### Preserve reproducibility

For each revised cleaning policy, record the version, input revision/hash, sequential exclusion counts, metric-specific counts, and comparison against the prior snapshot. Regenerate and validate all affected curves, coordinate the Gym Ranker consumer and verify representative cohorts and edge cases. Publish methodology descriptions that match the deployed artifacts. The measured-bodyweight correction has been applied to the new December 2026 snapshot; the other cleaning decisions await further work.


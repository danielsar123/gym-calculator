# Data pipeline roadmap

## Direction

Support the evolution of RankMyLift from powerlifting percentiles into an evidence-based fitness benchmarking platform, while maintaining transparent methodology, lightweight online reads and reproducible data preparation. This is also an engineering portfolio project, so statistical correctness, testability and clear explanations are central goals.

## Research context

The December 2026 RankMyLift research assessed 21 data resources and 24 feature concepts, with implementation designs and a phased roadmap. The following data pipeline priorities support the five highest-ranked feature concepts.

| Priority | Data work |
| --- | --- |
| 1 | Next loadable percentile target. The present ECDF arrays can support inverse lookup in Gym Ranker. Confirm their semantics and compatibility before changing generation. |
| 2 | Competition milestone explorer. Derive joint frequencies using same-record complete lifts and explicit cohort denominators. Individual lift ECDFs cannot establish the joint distribution. |
| 3 | [U.S. adult grip prototype](US-FITNESS.md) generates weighted quartiles from NHANES. Validate uncertainty and selection effects before expanding. Keep Canadian published norms separate pending protocol and reuse review. |
| 4 | Combined lift balance. Derive paired lift/total distributions from eligible complete records with transparent comparison cohorts. |
| 5 | Olympic weightlifting benchmarks. Evaluate source coverage, competition rules, reuse terms, cohort definitions and comparability before ingesting a new dataset. |

All priorities are proposed research recommendations and require implementation decisions. Time estimates and scores are qualitative.

## Foundations to develop alongside features

- Reproducible dataset release metadata and clear observation counts.
- Explicit validation of source eligibility and cohort boundaries, including plus classes and historical weight class mappings.
- Coordinated artifact versioning and consumer compatibility checks as new metrics are added.
- Measured artifact size, deserialization time and memory impact before adding high-dimensional distributions. Retain the offline generation approach wherever appropriate.
- Document population differences between competition results and general-population or health survey norms, including survey weighting and measurement protocols where applicable.

For product priorities and public implementation details, see the companion Gym Ranker repository's `docs/ROADMAP.md`.

## Military fitness prototype

The [five-country reference](MILITARY.md) adds a separate offline export for published fitness limits. It leaves the powerlifting methodology and manifest unchanged. Recheck each intake notice and applicable reuse terms before refreshing the snapshot. Additional roles need their own eligibility scope and verified event protocols.

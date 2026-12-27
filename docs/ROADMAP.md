# Data pipeline roadmap

## Current capabilities

| Feature | Status and limits |
| --- | --- |
| Powerlifting ranks and lift targets | The [competition snapshot](METHODOLOGY.md) supports inclusive ranks and individual lift targets. Each uses its metric-specific count. The lift cohorts include measured-bodyweight bands. DOTS and Wilks span all bodyweight bands. |
| Adult grip | The [US survey reference](US-FITNESS.md) contains weighted quartile cutoffs for adults aged 20+ in 2011–14. Replicate the uncertainty estimates and review differential response before expanding to narrower groups. Assess Canadian published norms independently. |
| Military fitness | The [five-country reference](MILITARY.md) describes one test per country. Recheck service rules, role eligibility, corrections and license scope for each intake. Reassess UK permissions before broader extraction. |
| Push-ups and pull-ups | The generator exports [US Marine Corps scoring scales and Norwegian recruit quartiles](DATA-CONTRACT.md#push-up-and-pull-up-references) together under one manifest. Neither source supports a national adult percentile by age. Any new population comparison needs compatible protocols, sampling evidence and reuse permission. |

## Research priorities

The December 2026 review evaluated 21 resources and 24 feature ideas. Three of its original five priorities remain research questions after the lift target and grip implementations.

1. **Competition milestones.** Count eligible lifts achieved in the same competition record. Separate lift curves cannot answer a joint-frequency question.
2. **Lift balance.** Derive paired lift and total distributions for complete records. Define comparison groups and explain whether the reference is normalized by bodyweight, performance or another measure.
3. **Olympic weightlifting.** Verify competition coverage, reuse rights and eligibility rules for the snatch, clean and jerk, and total before ingestion.

The historical aerobic and youth files remain [research-only](US-FITNESS.md#other-examined-files). Missing outcomes, protocol differences and survey design must be addressed before generating additional public comparisons.

## Checks for changes

- Reproducible dataset release metadata and clear observation counts.
- Explicit validation of source eligibility and cohort boundaries, including plus classes and historical weight class mappings.
- Coordinated artifact versioning and consumer compatibility checks as new metrics are added.
- Measured artifact size, deserialization time and memory impact before adding high-dimensional distributions. Retain the offline generation approach wherever appropriate.
- Document population differences between competition results and general-population or health survey norms, including survey weighting and measurement protocols where applicable.

For product priorities and public implementation details, see the companion Gym Ranker repository's `docs/ROADMAP.md`.

# U.S. fitness survey evidence and methods

Only the adult grip analysis feeds RankMyLift. The other files inform future research. The source inventory comprises 17 SAS transport files and their 17 HTML codebooks under the ignored `Data/CDC-US` directory. All matched the acquisition checksums. Those hashes detect subsequent changes but cannot establish publisher authenticity. See the [data contract](DATA-CONTRACT.md#adult-grip-reference) and [generation steps](../README.md#generate-references-locally).

## Adult grip strength

Sources are CDC, National Center for Health Statistics, National Health and Nutrition Examination Survey, [2011–12 grip](https://wwwn.cdc.gov/Nchs/Data/Nhanes/Public/2011/DataFiles/MGX_G.htm) and [demographics](https://wwwn.cdc.gov/Nchs/Data/Nhanes/Public/2011/DataFiles/DEMO_G.htm), [2013–14 grip](https://wwwn.cdc.gov/Nchs/Data/Nhanes/Public/2013/DataFiles/MGX_H.htm) and [demographics](https://wwwn.cdc.gov/Nchs/Data/Nhanes/Public/2013/DataFiles/DEMO_H.htm).

| Cycle | Interviewed | Examined | Grip file ages 6+ | Combined result | Age 20+ in grip file | Usable age 20+ |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 2011–12 | 9,756 | 9,338 | 7,821 | 7,064 | 5,319 | 4,688 |
| 2013–14 | 10,175 | 9,813 | 8,291 | 7,677 | 5,588 | 5,106 |

A trained examiner adjusted a hand dynamometer and gave a practice attempt. The protocol used three attempts per hand, alternating hands and allowing 60 seconds between readings on the same side. Participants usually stood. People with limitations could sit. Recent surgery could exclude one hand. Across all ages, 243 people tested only one hand and 1,128 were untested. Among adults, 1,113 of 10,907 lacked a usable combined score. Missingness may correlate with physical limitations. Exam weights cannot fully correct test-specific selection.

Within cycle, require a unique matching examined respondent by SEQN, a positive WTMEC2YR, RIDAGEYR ≥ 20, RIAGENDR 1 or 2, MGDEXSTS 1 and positive MGDCGSZ. Retain both postures and the released combined value. Every retained value agreed with the sum of the largest reading from each hand within 0.01 kg. No imputation, clinical exclusions beyond the exam protocol, bodyweight adjustment or competition data enter the comparison. Age is at screening. Public ages 80+ share code 80. The last band covers all ages 70 and over.

### Estimates and precision

Follow the [NCHS weighting tutorial](https://wwwn.cdc.gov/nchs/nhanes/tutorials/weighting.aspx). Pool comparable cycles with WTMEC2YR / 2. The estimand describes the 2011–14 U.S. civilian noninstitutionalized population with measured bilateral results, subject to nonresponse. Within each group sort combined kg at tenth precision. At each score sum weights up to and including all ties, then divide by all valid group weights. Take the first score reaching each target share. The UI reports bands to avoid interpolating ranks or estimating extremes. Counts are actual people.

| Age | Women n | P25 / median / P75 kg | Men n | P25 / median / P75 kg |
| --- | ---: | --- | ---: | --- |
| 20–29 | 858 | 53.2 / 59.5 / 66.5 | 895 | 83.0 / 94.1 / 106.1 |
| 30–39 | 860 | 54.6 / 61.5 / 68.1 | 854 | 87.6 / 98.1 / 109.4 |
| 40–49 | 881 | 53.5 / 60.0 / 66.7 | 807 | 84.8 / 94.8 / 105.1 |
| 50–59 | 827 | 50.1 / 55.6 / 62.1 | 792 | 78.7 / 89.2 / 97.9 |
| 60–69 | 785 | 46.1 / 51.9 / 57.6 | 776 | 72.1 / 84.0 / 93.5 |
| 70+ | 755 | 35.9 / 42.8 / 50.0 | 704 | 60.3 / 70.7 / 80.0 |

Use the [NCHS variance approach](https://wwwn.cdc.gov/nchs/nhanes/tutorials/varianceestimation.aspx). For a cutoff x and weighted share p, sum w × (I[score ≤ x] − p) / group weight by SDMVPSU within SDMVSTRA, retaining the full exam design with zeros outside the group. Within each stratum multiply the sum of squared deviations from the PSU mean by m/(m−1) for m units. Sum across strata and take the square root. All groups had 32 design degrees of freedom. The largest estimated standard error of the share at a fixed cutoff was 3.32 percentage points. This diagnostic does not estimate uncertainty in kg for a data-selected quantile.

Provisional engineering checks stop generation below 200 observations or 15 design degrees of freedom, above five percentage points of fixed-cut standard error, or for indistinct cuts. These are project choices. [NCHS reliability criteria](https://wwwn.cdc.gov/nchs/nhanes/tutorials/ReliabilityOfEstimates.aspx) for proportions do not establish quantile precision. Before wider use, replicate the design in a survey package, invert design-based CDF intervals for the quantiles and review response rates by group. Avoid subdividing by body mass without a new precision study.

### Checks and sensitivity

An independent decode reproduced all 36 weighted thresholds. Excluding 767 adults with at least one questionable trial effort changed each pooled threshold by at most 0.5 kg. Restricting to standing tests removed 357 participants, including 221 aged 70+. In that group the medians rose from 70.7 to 71.3 kg for men and from 42.8 to 43.8 kg for women. Retaining the published combined score avoids selecting solely on ability to stand.

For comparison with [Perna et al., table 1](https://stacks.cdc.gov/view/cdc/90691/cdc_90691_DS1.pdf#page=15), restricting to men aged 20–29 standing in 2011–12 reproduced n = 454 and the median of 208.1 lb. The weighted mean was 210.149 lb versus 210.2 reported. The small difference remains unresolved. This comparison covers one subgroup.

## Other examined files

Counts below are unweighted file checks, before further quality filters. Never treat absent values as zero. Keep surveys and protocols separate.

| File and measurement | Ages | Recorded / file rows | Missing or incomplete |
| --- | --- | ---: | ---: |
| [CVX_C](https://wwwn.cdc.gov/Nchs/Data/Nhanes/Public/2003/DataFiles/CVX_C.htm) CVDESVO2, estimated mL/kg/min | 12–49 | 2,809 / 4,663 | 1,854 |
| [Y_PLX](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_PLX.htm) MPXPLANK, seconds holding forearm plank | 3–15 | 1,431 / 1,576 | 145 |
| [Y_MPX](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_MPX.htm) MPXPULL, horizontal low-bar repetitions to a strap target | 5–15 | 1,310 / 1,345 | 35 |
| [Y_MGX](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_MGX.htm) MGDCGSZ, sum of best grip per hand in kg | 6–15 | 1,206 / 1,224 | 18 |
| [Y_LMX](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_LMX.htm) seated knee extension dynamometer, three peak forces per leg in lb, LBMSSTS complete | 6–15 | 1,177 / 1,224 | 47 |
| [Y_CEX](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_CEX.htm) CEDEXLEN, maximal treadmill seconds excluding warm-up and recovery | 6–11 | 682 / 732 | 50 |
| [Y_CVX](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_CVX.htm) CVDESVO2, submaximal treadmill estimate | 12–15 | 451 / 492 | 41 |

**Cardiovascular fitness.** NHANES 2003–04 used eight treadmill protocols with two three-minute work stages and heart-rate extrapolation. Of 4,663 records, 1,439 were untested and 415 had no estimate despite testing. Medical screening, pregnancy, early stops and unreliable heart-rate responses limit comparability. Do not substitute watch estimates or directly measured laboratory values. [DEMO_C](https://wwwn.cdc.gov/Nchs/Data/Nhanes/Public/2003/DataFiles/DEMO_C.htm) has 10,122 interviews and 9,643 positive exam weights. For that cycle use WTMEC2YR, SDMVSTRA and SDMVPSU. CDC recommends pooling 1999–2002 with 2003–04. This requires additional data, protocol harmonization and special six-year weights using the earlier four-year weight. No earlier cycles were acquired.

**Youth fitness.** [Y_DEMO](https://wwwn.cdc.gov/Nchs/Data/Nnyfs/Public/2012/DataFiles/Y_DEMO.htm) provides 1,640 interviews, 1,576 positive WTMEC exam weights, a single stratum and 15 masked PSUs. Use the separate 2012 survey design and screening age. Do not pool with continuous NHANES. In plank, 118 attempts marked complete had no measurable hold, 111 among ages 3–5. Modified pull-ups include 318 measured zeros. Neither a vertical pull-up nor a generic home plank is interchangeable with the survey protocol. The treadmill tests cover different ages and endpoints. Before reporting any child comparisons, reproduce the [NCHS broad age-band tables](https://www.cdc.gov/nchs/data/databriefs/db139_table.pdf), reconcile exclusions and check uncertainty and disclosure risk. Published combined grip counts total 1,198 versus 1,206 available scores.

**Body measures.** Recorded BMXWT in kg covers 9,529/9,643 in BMX_C, 9,243/9,338 in BMX_G, 9,723/9,813 in BMX_H and 1,571/1,576 in Y_BMX. Weight and height are possible covariates. Dividing grip by weight changes the question, introduces exclusions and may disadvantage larger people. Evaluate scaling separately.

## Use and disclosure

The [NCHS Data User Agreement](https://www.cdc.gov/nchs/policy/data-user-agreement.html) permits statistical analysis and reporting. Publishing these broad aggregate reference tables and comparing a supplied total against fixed cutoffs appears consistent with that purpose. This is an interpretation of the public terms. It does not imply a separate product approval. The agreement limits the purpose of use and does not expressly address commercial calculators. Confirm that a proposed monetization or redistribution model preserves that purpose before proceeding. Do not attempt identification, link identifiable records, or investigate disclosure protections. Participant keys are confined to same-cycle survey component joins. Only thresholds, group counts and source metadata reach the application.

Follow [CDC agency material guidance](https://www.cdc.gov/other/agencymaterials.html) and [NHANES citation guidance](https://wwwn.cdc.gov/nchs/nhanes/NhanesCitation.aspx). The original source material is available from CDC at no charge. Give prominent source and non-endorsement information, preserve the meaning of the original material, open source links separately and avoid agency logos and third-party content. RankMyLift produced the analysis independently. The references and analysis imply no endorsement by CDC, ATSDR, HHS or the U.S. government.

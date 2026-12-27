# Military fitness reference

Reviewed 27 December 2026 UTC. The prototype compares self-reported performances with the numerical requirements of **one named test per country**. The selection covers different services, jobs and stages of recruitment. These five examples cannot establish a country's overall difficulty or anyone's eligibility, medical fitness or chance of acceptance.

## Published targets

Each pair gives the male and female limits, respectively. A single value applies to both. Times use minutes and seconds unless marked otherwise. Finishing times are maximums. All other measurements, including hold times, are minimums. Ties count.

| Service and stage | Required performances | Important distinctions |
| --- | --- | --- |
| [US Marine Corps general Initial Strength Test, NAVMC 1200.1M, p. xii](https://www.marines.mil/Portals/1/Publications/NAVMC%201200.1M%20%28SECURED%29.pdf?ver=QvLxU3pzxGuEJ9nrIYZD5A%3D%3D#page=14) | 1.5 miles in 13:30 / 15:00, plank 0:40, and either 3 / 1 dead-hang pull-ups or 34 / 15 push-ups | Effective 1 October 2026. [Parris Island, §11](https://www.mcrdpi.marines.mil/Portals/76/Docs/DepotOrders/Current%20Depot%20Orders%20as%20of%2017%20May%202023/A.%20SSIC%201000%20-%20Military%20Personnel/DepO%201513.6H%20Recruit%20Training%20Order.pdf?ver=Q1FbE8r30ONoH_Eb6ZUeZw%3D%3D#page=52) describes pull-ups first and a two-minute push-up alternative. Designated occupations can require ammunition-can lifts and different limits. |
| [British Army, regular Infantry Soldier](https://jobs.army.mod.uk/roles/infantry/infantry-soldier/) | 2 km in 10:15, 3.1 m seated throw with a 4 kg ball, 76 kg mid-thigh pull | [Assessment procedure](https://jobs.army.mod.uk/how-to-join/can-i-apply/fitness/) requires an 800 m warm-up. Use the longest of three wall-supported throws and the better of two five-second dynamometer pulls. Excludes reserve limits. A deadlift does not measure the fixed-bar pull. |
| [New Zealand Army, Induction Day Entry Fitness Level](https://www.defencecareers.mil.nz/army/how-do-i-join/the-joining-process/medical-and-health) | 2.4 km in 12:00 / 14:00 and 15 / 8 press-ups | Applies after selection for an intake. Assessment Day and ongoing fitness tests differ. The entry page does not specify the press-up time window. Use an Induction Day result and avoid inferring equivalence with another service. |
| [Spain, Tropa y Marinería, BOE-A-2026-436, appendix 4](https://www.boe.es/diario_boe/txt.php?id=BOE-A-2026-436) | 2 km in 11:54 / 12:58, plank 0:40, 9 / 5 push-ups, agility circuit in 15.4 / 17.1 seconds | Published 8 January 2026. Two minutes for push-ups with a 10 cm chin pad. The plank requires legs together and ends on the second warning. The seated-start slalom includes a ball retrieval and return sprint. Two attempts are allowed. Discard hundredths on the valid circuit time. |
| [Brazil, Naval Academy CPAEN 2026, §12.4](https://www.inscricao.marinha.mil.br/marinha/home/upload/2026/Escola%20Naval%20%28CPAEN%29/Edital%20CPAEN%202026-005.pdf?id_file=10259#page=35) | 2.4 km in 14:30 / 16:00 and 50 m pool swim in 1:30 / 2:20 | The [amendment on p. 5](https://www.inscricao.marinha.mil.br/marinha/home/upload/2026/Escola%20Naval%20%28CPAEN%29/Edital%20CPAEN%202026-005.pdf?id_file=10259#page=5) supersedes the original male run limit of 14:00. Use a measured flat course or track. No swimming aids or support, with at most three seconds on a turn. The events take place on nonconsecutive days. |

Use a shared run time only when the distance and conditions match both protocols. The 2 km input assumes a standing start following the British warm-up. The US distance is 2,414.016 m. Keep it separate from 2,400 m even where a depot describes the latter as an approximation. Push-ups and planks have service-specific inputs. The calculator cannot verify form, sequence, recovery, equipment or timing accuracy.

The submitted results are hypothetical comparisons. No participant records, survey estimates, competitive percentiles, population weights or sample sizes enter the calculation. The selected thresholds do not vary by age within these tables. Separate age, citizenship, medical, trade and intake eligibility rules remain with the service.

## Reuse review

The narrow use here is to implement factual limits and write original instructions and calculations. The review identified a no-fee basis for that use in each case. It gives no general permission to redistribute site content, third-party works, seals, insignia, images, manuals or complete databases. The prototype includes source links, dates and credits and makes no claim of official endorsement.

- **United States.** The [Copyright Office](https://www.copyright.gov/help/faq/faq-protect.html) distinguishes facts and methods from creative expression. [17 USC §105(a)](https://www.law.cornell.edu/uscode/text/17/105) generally excludes US government works from US copyright. This is a domestic rule with exceptions. Use only the published numerical rules and independent descriptions.
- **United Kingdom.** The [UK government's copyright explanation](https://www.gov.uk/government/publications/report-and-impact-assessment-on-copyright-and-artificial-intelligence/report-on-copyright-and-artificial-intelligence) distinguishes facts from protectable expression. Only three numerical thresholds for one role and their testing conditions are used. No Open Government Licence was confirmed for the Army Jobs page. [MOD licensing guidance, §2.2](https://www.gov.uk/government/publications/ministry-of-defence-copyright-and-merchandising-information-and-documents/ministry-of-defence-copyright-licensing-information) covers text, diagrams and illustrations. Keep the factual scope and Crown credit. Obtain clearance before copying content or extracting a broader collection of roles.
- **New Zealand.** [Defence Careers terms](https://www.defencecareers.mil.nz/terms-and-conditions) permit free accurate reproduction with source and Crown copyright acknowledgement. Preserve the context, avoid misleading or derogatory use and exclude third-party content.
- **Spain.** [BOE terms, conditions 3 and 4](https://www.boe.es/informacion/aviso_legal/index.php) permit free commercial and noncommercial adaptation. Preserve meaning and the source date, identify independent calculations and avoid implying official status or support. Use the adaptation credit “Basado en datos de la [Agencia Estatal Boletín Oficial del Estado](https://www.boe.es)”.
- **Brazil.** [Law 9.610, art. 8 IV](https://www.planalto.gov.br/ccivil_03/leis/l9610.htm#art8) excludes official acts from copyright. This assessment treats the Navy's formal competition notice and amendment as official acts. The implementation uses only the facts in those provisions.

## Reproducing and refreshing the snapshot

1. Recheck each source, amendments and reuse conditions for the specified role and intake. Retain historical labels for older cycles. Confirm New Zealand's scoring protocol before considering shared press-up inputs. Revisit the UK licensing position if the scope grows.
2. Update `src/DataGenerator/Military/MilitaryGenerator.cs`, its review date and the boundary tests. See the [data contract](DATA-CONTRACT.md#military-fitness-reference) for the mirrored models.
3. Build and run the tests documented in the README. From the repository root, generate into a fresh path under the ignored artifacts directory. Existing files are protected against overwrite.

```powershell
dotnet run --project src/DataGenerator -- military artifacts/next/military-v1.json
```

4. Compare all groupings, values, units and attributions against the reviewed sources. Transfer only the small JSON reference to Gym Ranker's `GymRanker.BLL/Models/military-v1.json`. Review the normalized digest in `MilitaryComparison.cs`. The current LF-normalized SHA-256 is `90E2FD8E637090969F27A13C39A2EF087583FE4889D063BF0EA4F535EDC8E61F`.
5. Rebuild and test the consumer. Check exact limits, missing alternatives and both scoring tables. A source revision can change eligibility or the meaning of an event even if the numeric limit stays the same.

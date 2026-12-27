// Services/DataGeneratorService.cs
using CsvHelper;
using GymCalculator.DataGenerator.Models;
using GymCalculator.DataGenerator.Utilities;
using GymCalculator.Utilities;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GymCalculator.DataGenerator.Services
{
    public class DataGeneratorService
    {
        private static readonly decimal[] MaleWeightLimits = { 59, 66, 74, 83, 93, 105, 120 };
        private static readonly decimal[] FemaleWeightLimits = { 47, 52, 57, 63, 69, 76, 84 };
        private static readonly Regex SourceFilePattern = new(
            @"^openpowerlifting-(?<date>\d{4}-\d{2}-\d{2})(?:-(?<revision>[0-9a-f]{7,40}))?\.csv$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public void GeneratePerAgeWithPercentiles(string csvPath, string outDir)
        {
            // AgeClass -> Sex -> NormWeightClass -> Bucket
            var buckets = new Dictionary<string, Dictionary<string, Dictionary<string, Bucket>>>();

            long totalRows = 0;
            long skippedPlace = 0;
            long skippedAge = 0;
            long skippedSex = 0;
            long skippedBodyweight = 0;

            var numRecordsPerAgeClass = new Dictionary<string, long>(); // AgeClass -> count
            var artifactHashes = new SortedDictionary<string, string>(StringComparer.Ordinal);

            using var input = File.OpenRead(csvPath);
            var sourceHash = Convert.ToHexString(SHA256.HashData(input));
            input.Position = 0;
            using var reader = new StreamReader(input);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            while (csv.Read())
            {
                totalRows++;

                var r = csv.GetRecord<LifterRecord>();

                // skip DQ / NS / DD / G etc (anything non-numeric or <1)
                if (!int.TryParse(r.Place, out var place) || place < 1)
                {
                    skippedPlace++;
                    continue;
                }

                if (!double.TryParse(r.Age, NumberStyles.Float, CultureInfo.InvariantCulture, out var ageDouble))
                {
                    skippedAge++;
                    continue;
                }

                var ageInt = (int)Math.Floor(ageDouble);
                var ageClass = AgeClassHelper.ToAgeClass(ageInt);

                var sex = r.Sex?.Trim();
                if (!string.Equals(sex, "M", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(sex, "F", StringComparison.OrdinalIgnoreCase))
                {
                    skippedSex++;
                    continue;
                }

                // Use the measured bodyweight, matching the web application's cohort selection.
                var wc = NormalizeWeightClass(r.BodyweightKg, sex!);
                if (wc == null)
                {
                    skippedBodyweight++;
                    continue;
                }

                numRecordsPerAgeClass[ageClass] = numRecordsPerAgeClass.GetValueOrDefault(ageClass) + 1;
                var bySex = buckets.GetOrAdd(ageClass, () => new Dictionary<string, Dictionary<string, Bucket>>());
                var byWeight = bySex.GetOrAdd(sex!, () => new Dictionary<string, Bucket>());
                var bucket = byWeight.GetOrAdd(wc, () => new Bucket());

                var data = new LifterData(r);
                if (r.TestedEqualsYes()) bucket.Tested.Add(data);
                else bucket.Untested.Add(data);
            }

            foreach (var ageKv in buckets)
            {
                var ageClass = ageKv.Key;
                var safeName = ageClass.Replace('-', '_');
                var outputFile = Path.Combine(outDir, $"precomputed_{safeName}.json");

                // Global (per sex) Dots/Wilks distinct curves
                var globalBySex = new Dictionary<string, GlobalMetrics>();
                foreach (var sexKv in ageKv.Value)
                {
                    var lifters = sexKv.Value.Values
                        .SelectMany(b => b.Tested.Concat(b.Untested))
                        .ToList();

                    globalBySex[sexKv.Key] = new GlobalMetrics
                    {
                        Count = lifters.Count,
                        Dots = BuildGlobalCurve(lifters, ld => ld.Dots),
                        Wilks = BuildGlobalCurve(lifters, ld => ld.Wilks)
                    };
                }

                // Build Sex -> WeightClasses tree
                var sexTree = new Dictionary<string, SexNode>();
                foreach (var sexKv in ageKv.Value)
                {
                    var sexNode = new SexNode { WeightClasses = new Dictionary<string, WeightClassMetrics>() };

                    foreach (var wcKv in sexKv.Value)
                    {
                        var bucket = wcKv.Value;

                        var wcModel = new WeightClassMetrics
                        {
                            Tested = BuildTestGroupDistinct(bucket.Tested),
                            Untested = BuildTestGroupDistinct(bucket.Untested)
                        };

                        sexNode.WeightClasses[wcKv.Key] = wcModel;
                    }

                    sexTree[sexKv.Key] = sexNode;
                }

                var model = new PrecomputedAgeClass
                {
                    Global = globalBySex,
                    Sex = sexTree
                };

                Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
                using (var fs = File.Create(outputFile))
                using (var writer = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                {
                    JsonSerializer.Serialize(writer, model);
                }

                using var artifact = File.OpenRead(outputFile);
                artifactHashes[Path.GetFileName(outputFile)] = Convert.ToHexString(SHA256.HashData(artifact));
                Console.WriteLine($"Wrote {Path.GetFileName(outputFile)}");
            }

            var skippedRows = skippedPlace + skippedAge + skippedSex + skippedBodyweight;
            var sourceFileName = Path.GetFileName(csvPath);
            var sourceVersion = SourceFilePattern.Match(sourceFileName);
            var exportDate = DateOnly.TryParseExact(sourceVersion.Groups["date"].Value,
                "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)
                ? parsedDate : (DateOnly?)null;
            var revision = sourceVersion.Groups["revision"].Success
                ? sourceVersion.Groups["revision"].Value.ToLowerInvariant() : null;
            var manifest = new DatasetManifest
            {
                SourceExportDate = exportDate,
                SourceRevision = revision,
                SourceFileName = sourceFileName,
                SourceSha256 = sourceHash,
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                RecordsRead = totalRows,
                RecordsUsed = totalRows - skippedRows,
                ExcludedRecords = new Dictionary<string, long>
                {
                    ["Place"] = skippedPlace,
                    ["Age"] = skippedAge,
                    ["Sex"] = skippedSex,
                    ["Bodyweight"] = skippedBodyweight
                },
                ArtifactSha256 = artifactHashes
            };
            Directory.CreateDirectory(outDir);
            var manifestPath = Path.Combine(outDir, DatasetManifest.FileName);
            File.WriteAllText(manifestPath + ".tmp", JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(manifestPath + ".tmp", manifestPath, overwrite: true);
            Console.WriteLine($"Wrote {DatasetManifest.FileName}");

            Console.WriteLine("----- DATA GENERATION SUMMARY -----");
            Console.WriteLine($"Total rows read: {totalRows}");
            Console.WriteLine($"Total rows skipped: {skippedRows}");
            Console.WriteLine($"Total rows used: {totalRows - skippedRows}");
            Console.WriteLine($"Excluded by finishing place: {skippedPlace}");
            Console.WriteLine($"Excluded by age: {skippedAge}");
            Console.WriteLine($"Excluded by sex: {skippedSex}");
            Console.WriteLine($"Excluded by bodyweight: {skippedBodyweight}");
            Console.WriteLine();

            foreach (var kv in numRecordsPerAgeClass.OrderBy(k => k.Key))
            {
                Console.WriteLine($"AgeClass {kv.Key}: {kv.Value} records");
            }

            Console.WriteLine("-----------------------------------");

        }

        private TestGroupMetrics BuildTestGroupDistinct(List<LifterData> lifters)
        {
            var tg = new TestGroupMetrics { Equipment = new Dictionary<string, EquipmentMetrics>() };

            foreach (var (eq, list) in new[] { ("all", lifters) }
                     .Concat(lifters.GroupBy(ld => ld.Equipment).Select(g => (g.Key, g.ToList()))))
            {
                int benchCount = list.Count(ld => ld.Best3BenchKg > 0);
                int squatCount = list.Count(ld => ld.Best3SquatKg > 0);
                int deadliftCount = list.Count(ld => ld.Best3DeadliftKg > 0);

                var em = new EquipmentMetrics
                {
                    Count = list.Count, // group size (equip+tested)
                    Bench = benchCount < 2 ? null : BuildDistinctCurve(list.Select(ld => ld.Best3BenchKg), benchCount),
                    Squat = squatCount < 2 ? null : BuildDistinctCurve(list.Select(ld => ld.Best3SquatKg), squatCount),
                    Deadlift = deadliftCount < 2 ? null : BuildDistinctCurve(list.Select(ld => ld.Best3DeadliftKg), deadliftCount)
                };

                tg.Equipment[eq] = em;
            }

            return tg;
        }

        private MetricCurve? BuildGlobalCurve(List<LifterData> list, Func<LifterData, double> selector)
        {
            int before = list.Count;

            int missingAnyLift = list.Count(ld =>
                ld.Best3SquatKg <= 0 ||
                ld.Best3BenchKg <= 0 ||
                ld.Best3DeadliftKg <= 0);     // openpowerlifting csv included Wilks/Dots even if user didn't complete all three lifts, so filter to avoid skewing data

            var valid = list
                .Where(ld => ld.Best3SquatKg > 0 && ld.Best3BenchKg > 0 && ld.Best3DeadliftKg > 0)
                .Select(selector)
                .Where(v => v > 0)
                .ToList();

            int after = valid.Count;

            Console.WriteLine($"[GlobalCurve] Before: {before}, MissingAnyLift: {missingAnyLift}, After: {after}, Removed: {before - after}");

            if (after < 2) return null;

            var (vals, pcts) = PercentileCalculator.BuildMetricArrays(valid);
            return new MetricCurve { Count = after, Values = vals, Pcts = pcts };
        }


        private static MetricCurve BuildDistinctCurve(IEnumerable<double> values, int countForMetric)
        {
            var (vals, pcts) = PercentileCalculator.BuildMetricArrays(values);
            return new MetricCurve
            {
                Count = countForMetric, // lifters with >0 for THIS metric
                Values = vals,
                Pcts = pcts
            };
        }

        // Normalize actual bodyweight into the same upper-inclusive bands as Gym Ranker.
        private static string? NormalizeWeightClass(string rawBodyweight, string sex)
        {
            if (!decimal.TryParse(rawBodyweight, NumberStyles.Float, CultureInfo.InvariantCulture, out var bodyweight)
                || bodyweight <= 0)
                return null;

            var thresholds = string.Equals(sex, "F", StringComparison.OrdinalIgnoreCase)
                ? FemaleWeightLimits
                : MaleWeightLimits;

            foreach (var threshold in thresholds)
            {
                if (bodyweight <= threshold)
                    return threshold.ToString(CultureInfo.InvariantCulture);
            }

            return thresholds[^1].ToString(CultureInfo.InvariantCulture) + "+";
        }
    }
}

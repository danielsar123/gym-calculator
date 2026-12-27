using GymCalculator.DataGenerator.Models;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace GymCalculator.Tests.ArtifactValidation
{
    [Trait("Category", "Artifact")]
    public class PrecomputedSchemaArtifactTests
    {
        // Allowed IPF Open classes per sex:
        private static readonly HashSet<string> MaleWc = new(StringComparer.Ordinal)
            { "59","66","74","83","93","105","120","120+" };
        private static readonly HashSet<string> FemaleWc = new(StringComparer.Ordinal)
            { "47","52","57","63","69","76","84","84+" };

        [Fact]
        public void All_Files_Conform_To_Schema_And_Invariants()
        {
            var root = Environment.GetEnvironmentVariable("GYMCALC_PRECOMP_DIR");

            if (string.IsNullOrWhiteSpace(root))
            {
                throw new InvalidOperationException(
                    "GYMCALC_PRECOMP_DIR must be set for Artifact tests.");
            }

            Assert.True(Directory.Exists(root), $"Precomputed dir not found: {root}");

            var files = Directory.GetFiles(root, "precomputed_*.json");
            Assert.NotEmpty(files);

            int totalFiles = 0, totalCurves = 0, totalIssues = 0;

            foreach (var file in files)
            {
                totalFiles++;
                var json = File.ReadAllText(file);
                var model = JsonSerializer.Deserialize<PrecomputedAgeClass>(json);
                Assert.NotNull(model);

                // 1) Global per sex
                Assert.NotNull(model.Global);
                foreach (var sexEntry in model.Global)
                {
                    Assert.Matches("^(M|F)$", sexEntry.Key);
                    var gm = sexEntry.Value;
                    Assert.NotNull(gm);

                    foreach (var (name, curve) in new[] { ("Dots", gm.Dots), ("Wilks", gm.Wilks) })
                    {
                        if (curve is null) continue;
                        Assert.InRange(curve.Count, 2, gm.Count);
                        totalIssues += ValidateCurve($"{file}/Global/{sexEntry.Key}/{name}", curve);
                        totalCurves++;
                    }
                }

                // 2) Sex -> WeightClasses
                Assert.NotNull(model.Sex);
                Assert.Equal(model.Global.Keys.Order(), model.Sex.Keys.Order());
                foreach (var sexNodeKv in model.Sex)
                {
                    var sex = sexNodeKv.Key;
                    Assert.Matches("^(M|F)$", sex);

                    var wcMap = sexNodeKv.Value.WeightClasses;
                    Assert.NotNull(wcMap);
                    long baseCount = 0;

                    foreach (var wcKv in wcMap)
                    {
                        var wc = wcKv.Key;
                        if (sex == "M") Assert.Contains(wc, MaleWc);
                        if (sex == "F") Assert.Contains(wc, FemaleWc);

                        var wcm = wcKv.Value;
                        Assert.NotNull(wcm);

                        foreach (var (label, tg) in new[] { ("Tested", wcm.Tested), ("Untested", wcm.Untested) })
                        {
                            Assert.NotNull(tg);
                            var eqMap = tg.Equipment;
                            Assert.NotNull(eqMap);
                            Assert.NotEmpty(eqMap);

                            // "all" should exist
                            Assert.Contains("all", eqMap.Keys);
                            baseCount += eqMap["all"].Count;

                            foreach (var eqKv in eqMap)
                            {
                                var eq = eqKv.Key; // "all", "raw", "single-ply", etc.
                                var em = eqKv.Value;

                                Assert.InRange(em.Count, 0, eqMap["all"].Count);
                                foreach (var (name, curve) in new[] { ("Bench", em.Bench), ("Squat", em.Squat), ("Deadlift", em.Deadlift) })
                                {
                                    if (curve is null) continue;
                                    Assert.InRange(curve.Count, 2, em.Count);
                                    totalIssues += ValidateCurve($"{file}/{sex}/{wc}/{label}/{eq}/{name}", curve);
                                    totalCurves++;
                                }
                            }
                        }
                    }

                    // The all-equipment group counts every retained record once.
                    Assert.Equal(model.Global[sex].Count, baseCount);
                }
            }

            Console.WriteLine($"Validated {totalFiles} files, {totalCurves} curves, issues found: {totalIssues}");
            Assert.Equal(0, totalIssues);
        }

        [Fact]
        public void Manifest_Describes_Complete_And_Unmodified_Artifacts()
        {
            var root = Environment.GetEnvironmentVariable("GYMCALC_PRECOMP_DIR");
            if (string.IsNullOrWhiteSpace(root))
                throw new InvalidOperationException("GYMCALC_PRECOMP_DIR must be set for Artifact tests.");

            var manifest = JsonSerializer.Deserialize<DatasetManifest>(
                File.ReadAllText(Path.Combine(root, DatasetManifest.FileName)))!;
            Assert.Equal(1, manifest.ManifestVersion);
            Assert.Equal(1, manifest.MethodologyVersion);
            Assert.Equal("OpenPowerlifting", manifest.Source);
            Assert.Matches("^[0-9A-F]{64}$", manifest.SourceSha256);
            Assert.Equal(manifest.RecordsUsed + manifest.ExcludedRecords.Values.Sum(), manifest.RecordsRead);
            var files = Directory.GetFiles(root, "precomputed_*.json");
            Assert.Equal(files.Select(Path.GetFileName).Order(StringComparer.Ordinal),
                manifest.ArtifactSha256.Keys.Order(StringComparer.Ordinal));
            long recordsUsed = 0;
            foreach (var file in files)
            {
                var bytes = File.ReadAllBytes(file);
                Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), manifest.ArtifactSha256[Path.GetFileName(file)]);
                var artifact = JsonSerializer.Deserialize<PrecomputedAgeClass>(bytes)!;
                recordsUsed += artifact.Global.Values.Sum(group => (long)group.Count);
            }

            Assert.Equal(manifest.RecordsUsed, recordsUsed);
        }

        private static int ValidateCurve(string label, MetricCurve c)
        {
            int issues = 0;

            // Count & arrays
            if (c.Values is null || c.Pcts is null)
            {
                Console.WriteLine($"[ERR] {label}: Values/Pcts null");
                return 1;
            }
            if (c.Values.Length == 0 || c.Values.Length != c.Pcts.Length)
            {
                Console.WriteLine($"[ERR] {label}: Invalid array sizes ({c.Values.Length} vs {c.Pcts.Length})");
                return 1;
            }

            // An inclusive, unrounded competition ECDF must recover whole cumulative counts.
            double previous = 0;
            foreach (double pct in c.Pcts)
            {
                var observed = pct * c.Count / 100;
                var nearest = Math.Round(observed);
                if (nearest <= previous || Math.Abs(observed - nearest) > 1e-7)
                {
                    Console.WriteLine($"[ERR] {label}: {pct}% is inconsistent with {c.Count} observations");
                    issues++;
                    break;
                }
                previous = nearest;
            }

            // Distinct → strictly ascending Values
            if (c.Values[0] <= 0 || !IsStrictlyAscending(c.Values))
            {
                Console.WriteLine($"[ERR] {label}: Expected positive, strictly ascending values");
                issues++;
            }

            // Pcts non-decreasing, in [0,100]
            if (!IsNonDecreasing(c.Pcts))
            {
                Console.WriteLine($"[ERR] {label}: Pcts not non-decreasing");
                issues++;
            }
            if (c.Pcts.Any(p => p < 0 || p > 100))
            {
                Console.WriteLine($"[ERR] {label}: Pcts out of [0,100]");
                issues++;
            }

            // Endpoints: with inclusive ECDF and >=2 distinct points,
            // the first percentile is > 0 (Count(min)/Total * 100) and < 100.
            // With a single distinct point, it's 100.
            if (c.Pcts.Length >= 2)
            {
                // First percentile must be strictly between 0 and 100
                if (!(c.Pcts.First() > 0.0 && c.Pcts.First() < 100.0))
                {
                    Console.WriteLine($"[ERR] {label}: First percentile should be > 0 and < 100 for >=2 points (inclusive ECDF)");
                    issues++;
                }
                // Last percentile should be 100
                if (Math.Abs(c.Pcts.Last() - 100.0) > 1e-9)
                {
                    Console.WriteLine($"[ERR] {label}: Last percentile should be 100 for >=2 points");
                    issues++;
                }
            }
            else if (c.Pcts.Length == 1)
            {
                if (Math.Abs(c.Pcts[0] - 100.0) > 1e-9)
                {
                    Console.WriteLine($"[ERR] {label}: Single-point curve should be 100% (inclusive ECDF)");
                    issues++;
                }
            }

            // Count sanity: distinct arrays imply Count >= Values.Length (due to grouped duplicates)
            if (c.Count < c.Values.Length)
            {
                Console.WriteLine($"[ERR] {label}: Count ({c.Count}) < Values.Length ({c.Values.Length})");
                issues++;
            }

            return issues;
        }

        private static bool IsStrictlyAscending(double[] a)
        {
            for (int i = 1; i < a.Length; i++)
                if (!(a[i] > a[i - 1])) return false;
            return true;
        }

        private static bool IsNonDecreasing(double[] a)
        {
            for (int i = 1; i < a.Length; i++)
                if (a[i] < a[i - 1]) return false;
            return true;
        }
    }
}

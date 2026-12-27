using System.Security.Cryptography;
using System.Text.Json;

namespace GymCalculator.DataGenerator.Survey;

internal static class GripGenerator
{
    // Pin the reviewed releases. Review codebook changes before refreshing.
    private static readonly Dictionary<string, string> Sources = new()
    {
        ["DEMO_G"] = "EAF0525D1952626885AF3E935415A1F66AD62C18698080E7354789C125AF252D",
        ["DEMO_H"] = "F8F0CBB3085A323D4CDE22349B164878FEA1E64DBC404E65B5815C7816B547D7",
        ["MGX_G"] = "A91826169503B45EFE605D5B51A7B0937E9CDA2400011E38A6216A73200ED783",
        ["MGX_H"] = "49F0440F0BACF180BD9A674F5411C0BAE0230A8C2E5A90A41E8E6754BCB8607B"
    };

    internal record Exam(int Stratum, int Psu, double Weight, int Age, string Sex);
    internal record Reading(Exam Exam, double Kg);

    // Return the full adult denominator for the release manifest, including missing results.
    public static int Generate(string directory, string destination)
    {
        CdcTable Load(string name)
        {
            var bytes = File.ReadAllBytes(Path.Combine(directory, name + ".xpt"));
            if (Convert.ToHexString(SHA256.HashData(bytes)) != Sources[name])
                throw new InvalidDataException($"Unreviewed input {name}.");
            return new CdcTable(bytes, name);
        }

        List<Exam> design = [];
        List<Reading> readings = [];
        int surveyAdultCount = 0;
        foreach (var cycle in new[] { "G", "H" })
        {
            var demo = Load("DEMO_" + cycle);
            var grip = Load("MGX_" + cycle);
            var exams = new Dictionary<double, Exam>();
            for (int i = 0; i < demo.Count; i++)
            {
                double Get(string name) => demo.Read(i, name) ?? throw new InvalidDataException(name);
                if (Get("WTMEC2YR") <= 0) continue;
                var sex = Get("RIAGENDR") switch { 1 => "M", 2 => "F", _ => throw new InvalidDataException() };
                var exam = new Exam((int)Get("SDMVSTRA"), (int)Get("SDMVPSU"),
                    Get("WTMEC2YR") / 2, (int)Get("RIDAGEYR"), sex);
                exams.Add(Get("SEQN"), exam);
                design.Add(exam);
            }

            var seen = new HashSet<double>();
            int adults = 0, usable = 0;
            for (int i = 0; i < grip.Count; i++)
            {
                var id = grip.Read(i, "SEQN") ?? throw new InvalidDataException("Missing survey key.");
                if (!seen.Add(id) || !exams.TryGetValue(id, out var exam))
                    throw new InvalidDataException("Duplicate or unmatched grip exam.");
                if (exam.Age < 20) continue;
                adults++;
                if (grip.Read(i, "MGDEXSTS") != 1 || grip.Read(i, "MGDCGSZ") is not > 0) continue;
                double Best(int hand) => Enumerable.Range(1, 3)
                    .Max(t => grip.Read(i, $"MGXH{hand}T{t}")) ?? throw new InvalidDataException("Missing hand.");
                var kg = Math.Round(grip.Read(i, "MGDCGSZ")!.Value, 1);
                if (Math.Abs(Best(1) + Best(2) - kg) > .01)
                    throw new InvalidDataException("Combined grip disagrees with trials.");
                readings.Add(new(exam, kg));
                usable++;
            }
            surveyAdultCount += adults;
            Console.WriteLine($"{cycle}: {usable}/{adults} adults with both hands.");
        }

        var groups = readings.GroupBy(x => (x.Exam.Sex, Age: Math.Min(70, x.Exam.Age / 10 * 10)))
            .OrderBy(g => g.Key.Sex, StringComparer.Ordinal).ThenBy(g => g.Key.Age)
            .Select(g =>
            {
                var rows = g.OrderBy(x => x.Kg).ToArray();
                var cuts = new[] { .25, .50, .75 }.Select(p => Quantile(rows, p)).ToArray();
                var maxSe = cuts.Max(cut => CdfError(design, rows, cut));
                int df = rows.GroupBy(r => r.Exam.Stratum).Sum(s => s.Select(r => r.Exam.Psu).Distinct().Count() - 1);
                Console.WriteLine($"{g.Key} n={rows.Length}, kg={string.Join("/", cuts)}, df={df}, max CDF SE={maxSe:P2}");
                if (rows.Length < 200 || df < 15 || maxSe > .05 || !double.IsFinite(maxSe) || cuts.Distinct().Count() != 3)
                    throw new InvalidDataException("Group failed precision review.");
                return new { g.Key.Sex, g.Key.Age, Count = rows.Length, P25 = cuts[0], Median = cuts[1], P75 = cuts[2] };
            }).ToArray();

        if (groups.Length != 12) throw new InvalidDataException("Incomplete reference.");
        var snapshot = new { Version = "nhanes-grip-2011-14-v1", Sources, Groups = groups };
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destination))!);
        using var output = File.Open(destination, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, snapshot, new JsonSerializerOptions { WriteIndented = true });
        return surveyAdultCount;
    }

    internal static double Quantile(Reading[] sorted, double probability)
    {
        var target = probability * sorted.Sum(r => r.Exam.Weight);
        double sum = 0;
        foreach (var row in sorted)
        {
            sum += row.Exam.Weight;
            if (sum >= target) return row.Kg;
        }
        throw new InvalidDataException("No weighted observations.");
    }

    // Taylor linearization of the proportion at a fixed cut. Retain zero-contribution
    // PSUs outside the domain. This diagnostic is not an interval for the quantile.
    internal static double CdfError(IEnumerable<Exam> design, Reading[] group, double cut)
    {
        double total = group.Sum(r => r.Exam.Weight);
        double p = group.Where(r => r.Kg <= cut).Sum(r => r.Exam.Weight) / total;
        var scores = group.GroupBy(r => (r.Exam.Stratum, r.Exam.Psu))
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Exam.Weight * ((r.Kg <= cut ? 1 : 0) - p)) / total);
        double variance = 0;
        foreach (var stratum in design.Select(e => (e.Stratum, e.Psu)).Distinct().GroupBy(k => k.Stratum))
        {
            var units = stratum.Select(k => scores.GetValueOrDefault(k)).ToArray();
            if (units.Length < 2) throw new InvalidDataException("Incomplete survey design.");
            var mean = units.Average();
            variance += units.Length * units.Sum(v => Math.Pow(v - mean, 2)) / (units.Length - 1);
        }
        return Math.Sqrt(variance);
    }
}

using System.Text.Json;

namespace GymCalculator.DataGenerator.Repetitions;

internal sealed record ReferenceTable<T>(string Version, string Source, string Credit, T[] Groups);
internal sealed record EventScale(int Minimum, int Maximum, int Floor, int Cap);
internal sealed record PftGroup(int Start, int? End, string Table, EventScale Push, EventScale Pull);
internal sealed record RepQuartiles(int Lower, int Median, int Upper);
internal sealed record RecruitGroup(string Sex, RepQuartiles Push, RepQuartiles Pull);

internal static class RepetitionGenerator
{
    // MCO 6100.13A, enclosure 1, table 2-2. The website scores one event at a time.
    private static PftGroup Group(int start, int? end, string table, int pushMin, int pushMax, int pullMin, int pullMax)
        => new(start, end, table, new(pushMin, pushMax, 40, 70),
            new(pullMin, pullMax, table == "M" ? 40 : 60, 100));

    internal static ReferenceTable<PftGroup> Marines() => new("usmc-pft-v1",
        "https://www.marines.mil/Portals/1/Publications/MCO%206100.13A%20W%20ADMIN%20CH-5%20%28SECURED%29.pdf?ver=_Cd9D-v4wfAiMrAXq3Y-Mw%3D%3D#page=34",
        "Marine Corps Order 6100.13A, Administrative Change 5, table 2-2",
    [
        Group(17, 20, "M", 42, 82, 4, 20),
        Group(21, 25, "M", 40, 87, 5, 23),
        Group(26, 30, "M", 39, 84, 5, 23),
        Group(31, 35, "M", 36, 80, 5, 23),
        Group(36, 40, "M", 34, 76, 5, 21),
        Group(41, 45, "M", 30, 72, 5, 20),
        Group(46, 50, "M", 25, 68, 4, 19),
        Group(51, null, "M", 20, 64, 3, 18),
        Group(17, 20, "F", 19, 42, 1, 7),
        Group(21, 25, "F", 18, 48, 3, 11),
        Group(26, 30, "F", 18, 50, 4, 12),
        Group(31, 35, "F", 16, 46, 3, 11),
        Group(36, 40, "F", 14, 43, 3, 10),
        Group(41, 45, "F", 12, 41, 2, 8),
        Group(46, 50, "F", 11, 40, 2, 6),
        Group(51, null, "F", 10, 38, 2, 4)
    ]);

    internal static ReferenceTable<RecruitGroup> Recruits() => new("norwegian-recruits-v1",
        "https://pmc.ncbi.nlm.nih.gov/articles/PMC10100210/#sms14238-fig-0004",
        "Anders Aandstad’s study of Norwegian conscripts (2023), © 2022 the author. " +
        "RankMyLift adapted figure 4A and 4C to compare 2016 push-ups and 2020 vertical pull-ups. " +
        "CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/).",
    [
        new("M", new(19, 27, 35), new(4, 8, 12)),
        new("F", new(3, 10, 16), new(0, 0, 1))
    ]);

    internal static void Validate(PftGroup[] groups)
    {
        (int Start, int? End)[] expected =
            [(17, 20), (21, 25), (26, 30), (31, 35), (36, 40), (41, 45), (46, 50), (51, null)];
        foreach (var table in new[] { "M", "F" })
        {
            var bands = groups.Where(g => g.Table == table).Select(g => (g.Start, g.End));
            if (!bands.SequenceEqual(expected))
                throw new InvalidDataException($"Missing, duplicate or out-of-order PFT age band in table {table}.");
        }

        static bool Valid(EventScale scale, int floor, int cap) =>
            scale.Minimum > 0 && scale.Maximum > scale.Minimum && scale.Floor == floor && scale.Cap == cap;

        if (groups.Length != 2 * expected.Length ||
            groups.Any(g => !Valid(g.Push, 40, 70) || !Valid(g.Pull, g.Table == "M" ? 40 : 60, 100)))
            throw new InvalidDataException("Invalid PFT event limits or scoring table.");
    }

    internal static void Validate(RecruitGroup[] groups)
    {
        // A zero matches both the lower quartile and median for women's vertical pull-ups.
        static bool Valid(RepQuartiles q) => q.Lower >= 0 && q.Lower <= q.Median && q.Median <= q.Upper;
        if (groups.Length != 2 || !groups.Select(g => g.Sex).ToHashSet().SetEquals(["M", "F"]) ||
            groups.Any(g => !Valid(g.Push) || !Valid(g.Pull)))
            throw new InvalidDataException("Invalid recruit groups or quartiles.");
    }

    internal static void Write(string directory)
    {
        var pft = Marines();
        var recruits = Recruits();
        Validate(pft.Groups);
        Validate(recruits.Groups);
        Directory.CreateDirectory(directory);
        Save("usmc-v1.json", pft);
        Save("norwegian-recruits-v1.json", recruits);

        void Save<T>(string filename, ReferenceTable<T> table)
        {
            using var file = File.Open(Path.Combine(directory, filename), FileMode.CreateNew, FileAccess.Write);
            JsonSerializer.Serialize(file, table, new JsonSerializerOptions { WriteIndented = true });
        }
    }
}

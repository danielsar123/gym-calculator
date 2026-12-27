using GymCalculator.DataGenerator;
using GymCalculator.DataGenerator.Models;
using GymCalculator.DataGenerator.Repetitions;
using System.Security.Cryptography;
using System.Text.Json;

namespace GymCalculator.Tests.Unit;

[Trait("Category", "Unit")]
public class RepetitionGeneratorTests
{
    [Fact]
    public void RepetitionsExportIncludesBothSourceTablesAndExactFileHashes()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var output = Path.Combine(folder.FullName, "Repetitions");
            Assert.Equal(0, Program.Main(["repetitions", output]));
            Assert.Throws<IOException>(() => Program.Main(["repetitions", output]));
            Assert.Equal(3, Directory.GetFiles(output).Length);

            using var manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, DatasetManifest.FileName)));
            var root = manifest.RootElement;
            Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
            Assert.Equal("Repetitions", root.GetProperty("Dataset").GetString());
            var hashes = root.GetProperty("ArtifactSha256");
            Assert.Equal(2, hashes.EnumerateObject().Count());

            ReferenceTable<T> Read<T>(string name)
            {
                var bytes = File.ReadAllBytes(Path.Combine(output, name));
                Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), hashes.GetProperty(name).GetString());
                return JsonSerializer.Deserialize<ReferenceTable<T>>(bytes)!;
            }

            var pft = Read<PftGroup>("usmc-v1.json");
            Assert.Equal("usmc-pft-v1", pft.Version);
            Assert.StartsWith("https://www.marines.mil/", pft.Source);
            Assert.Contains("table 2-2", pft.Credit);
            Assert.Equal(16, pft.Groups.Length);
            Assert.Equal(789, pft.Groups.Sum(g =>
                g.Push.Maximum - g.Push.Minimum + 1 + g.Pull.Maximum - g.Pull.Minimum + 1));
            var band = pft.Groups.Single(g => g.Table == "M" && g.Start == 21);
            Assert.Equal(new EventScale(40, 87, 40, 70), band.Push);
            Assert.Equal(new EventScale(5, 23, 40, 100), band.Pull);
            var senior = pft.Groups.Single(g => g.Table == "F" && g.End == null);
            Assert.Equal(51, senior.Start);
            Assert.Equal(new EventScale(2, 4, 60, 100), senior.Pull);

            var study = Read<RecruitGroup>("norwegian-recruits-v1.json");
            Assert.Equal("norwegian-recruits-v1", study.Version);
            Assert.Contains("PMC10100210", study.Source);
            Assert.Contains("Anders Aandstad", study.Credit);
            Assert.Contains("https://creativecommons.org/licenses/by/4.0/", study.Credit);
            Assert.Equal(new RecruitGroup("M", new(19, 27, 35), new(4, 8, 12)), study.Groups.Single(g => g.Sex == "M"));
            Assert.Equal(new RecruitGroup("F", new(3, 10, 16), new(0, 0, 1)), study.Groups.Single(g => g.Sex == "F"));
        }
        finally { folder.Delete(recursive: true); }
    }

    [Fact]
    public void InvalidScalesAndOverlappingBandsAreRejected()
    {
        var rows = RepetitionGenerator.Marines().Groups;
        var first = rows[0];
        rows[0] = first with { End = rows[1].Start };
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows));
        rows[0] = first with { Push = first.Push with { Minimum = first.Push.Maximum } };
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows));
        rows[0] = first with { Pull = first.Pull with { Floor = 60 } };
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows));
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows[1..]));
    }

    [Fact]
    public void RecruitQuartilesAllowZeroAndTiesButRequireNonnegativeOrderedCutoffsForBothTables()
    {
        var rows = RepetitionGenerator.Recruits().Groups;
        RepetitionGenerator.Validate(rows);
        var first = rows[0];
        rows[0] = first with { Sex = rows[1].Sex };
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows));
        rows[0] = first with { Push = new(-1, 2, 3) };
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows));
        rows[0] = first with { Pull = new(1, 3, 2) };
        Assert.Throws<InvalidDataException>(() => RepetitionGenerator.Validate(rows));
    }
}

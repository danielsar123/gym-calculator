using GymCalculator.DataGenerator.Military;
using System.Text.Json;

namespace GymCalculator.Tests.Unit;

[Trait("Category", "Unit")]
public class MilitaryGeneratorTests
{
    [Fact]
    public void ExportIncludesReviewedSourcesAndDoesNotReplaceExistingData()
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            MilitaryGenerator.Write(path);
            Assert.Throws<IOException>(() => MilitaryGenerator.Write(path));
            var reference = JsonSerializer.Deserialize<MilitarySnapshot>(File.ReadAllText(path))!;
            Assert.Equal("military-v1", reference.Version);
            Assert.Equal(13, reference.Movements.Length);
            MilitaryGenerator.Validate(reference);
            var run = reference.Tests.Single(t => t.Code == "BR").Requirements.SelectMany(g => g)
                .Single(r => r.Key == "run24");
            Assert.Equal(870m, run.Male); // Corrected CPAEN notice
            Assert.Equal(960m, run.Female);
            var us = reference.Tests.Single(t => t.Code == "US");
            Assert.Equal(3, us.Requirements.Length);
            Assert.Single(us.Requirements, r => r.Length == 2);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void RejectsMissingReferenceOrProtocol()
    {
        var data = MilitaryGenerator.Create();
        data.Tests[0] = data.Tests[0] with { Source = "" };
        Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
        data = MilitaryGenerator.Create();
        data.Movements[0] = data.Movements[0] with { Protocol = "" };
        Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
    }

    [Fact]
    public void RejectsUnitThatChangesAnEventsScoringDirection()
    {
        var data = MilitaryGenerator.Create();
        int run = Array.FindIndex(data.Movements, m => m.Key == "run2");
        data.Movements[run] = data.Movements[run] with { Unit = "hold" };
        Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
    }

    public static TheoryData<string, decimal, decimal> InputLimits => new()
    {
        { "mile", 5999m, 1.5m },
        { "plank", 5999m, 0.5m },
        { "pull", 999m, 2.5m },
        { "agility", 999.9m, 15.41m },
        { "throw", 999.99m, 3.101m },
        { "thigh", 999.99m, 76.001m }
    };

    [Theory]
    [MemberData(nameof(InputLimits))]
    public void BothThresholdsMustBeRepresentable(string key, decimal maximum, decimal tooPrecise)
    {
        var data = MilitaryGenerator.Create();
        var group = data.Tests.SelectMany(test => test.Requirements).Single(g => g.Any(t => t.Key == key));
        int index = Array.FindIndex(group, t => t.Key == key);
        var valid = new Target(key, maximum, maximum);
        group[index] = valid;
        MilitaryGenerator.Validate(data);
        foreach (decimal invalid in new[] { 0m, -1m, maximum + 1m, tooPrecise })
        {
            group[index] = valid with { Male = invalid };
            Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
            group[index] = valid with { Female = invalid };
            Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
        }
    }

    [Fact]
    public void RejectsEmptyUnknownAndDuplicateRequirements()
    {
        var data = MilitaryGenerator.Create();
        var rows = data.Tests[0].Requirements;
        rows[0] = [];
        Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
        rows[0] = [new("unlisted", 1, 1)];
        Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
        rows[0] = rows[1];
        Assert.Throws<InvalidDataException>(() => MilitaryGenerator.Validate(data));
    }
}

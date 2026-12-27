using GymCalculator.DataGenerator;
using GymCalculator.DataGenerator.Models;
using System.Text.Json;

namespace GymCalculator.Tests.Unit;

[Trait("Category", "Unit")]
public class GeneratorCommandTests
{
    [Fact]
    public void OnlyRecognizedCsvOptionsMayUseConfiguredPaths()
    {
        Assert.True(Program.IsCsvInvocation([]));
        Assert.True(Program.IsCsvInvocation(["--input", "source.csv", "--output=folder"]));
        Assert.True(Program.IsCsvInvocation(["input=source.csv", "/output", "folder"]));
        Assert.True(Program.IsCsvInvocation(["--DataGenerator:InputCsvPath=source.csv"]));
        Assert.False(Program.IsCsvInvocation(["--repetitions", "folder"]));
        Assert.False(Program.IsCsvInvocation(["--references", "Data/CDC-US", "folder"]));
        Assert.False(Program.IsCsvInvocation(["--input", "source.csv", "--outpt", "folder"]));
        Assert.False(Program.IsCsvInvocation(["--input", "--output", "folder"]));
        Assert.False(Program.IsCsvInvocation(["--output="]));
        Assert.False(Program.IsCsvInvocation(["--input"]));
        Assert.False(Program.IsCsvInvocation(["military=target"]));
    }

    [Fact]
    public void MalformedCommandsCannotTriggerTheConfiguredPowerliftingExport()
    {
        Assert.Equal(1, Program.Main(["references"]));
        Assert.Equal(1, Program.Main(["references", "Data/CDC-US"]));
        Assert.Equal(1, Program.Main(["references", "Data/CDC-US", "--output"]));
        Assert.Equal(1, Program.Main(["repetitions"]));
        Assert.Equal(1, Program.Main(["repetitions", " "]));
        Assert.Equal(1, Program.Main(["repetitions", "--output", "invalid"]));
        Assert.Equal(1, Program.Main(["grip"]));
        Assert.Equal(1, Program.Main(["grip", "Data/CDC-US"]));
        Assert.Equal(1, Program.Main(["grip", "Data/CDC-US", " "]));
        Assert.Equal(1, Program.Main(["military"]));
        Assert.Equal(1, Program.Main(["military", "--output", "invalid"]));
        Assert.Equal(1, Program.Main(["military", "--help"]));
        Assert.Equal(1, Program.Main(["unknown"]));
    }

    [Fact]
    public void ExportsRemainIndependentAndRejectUnreviewedInputs()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var csv = Path.Combine(folder.FullName, "test.csv");
            File.WriteAllLines(csv, [
                "Place,Age,Sex,BodyweightKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,25,F,62,Yes,Raw,100,125,150,400,425"
            ]);
            var powerlifting = Path.Combine(folder.FullName, "competition");
            Assert.Equal(0, Program.Main(["--input", csv, "--output", powerlifting]));
            var manifest = Path.Combine(powerlifting, DatasetManifest.FileName);
            var original = File.ReadAllText(manifest);
            Assert.Equal(1, JsonSerializer.Deserialize<DatasetManifest>(original)!.RecordsUsed);

            var military = Path.Combine(folder.FullName, "military.json");
            Assert.Equal(0, Program.Main(["military", military]));
            Assert.Throws<IOException>(() => Program.Main(["military", military]));
            File.WriteAllText(Path.Combine(folder.FullName, "DEMO_G.xpt"), "unreviewed");
            var grip = Path.Combine(folder.FullName, "grip.json");
            var failure = Assert.Throws<InvalidDataException>(() => Program.Main(["grip", folder.FullName, grip]));
            Assert.Contains("Unreviewed input DEMO_G", failure.Message);
            Assert.False(File.Exists(grip));
            var staged = Path.Combine(folder.FullName, "references");
            Assert.Throws<InvalidDataException>(() => Program.Main(["references", folder.FullName, staged]));
            Assert.False(Directory.Exists(staged));
            Assert.Empty(Directory.EnumerateDirectories(folder.FullName, ".references-*"));
            Assert.Throws<IOException>(() => Program.Main(["references", folder.FullName, powerlifting]));
            Assert.Equal(original, File.ReadAllText(manifest));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}

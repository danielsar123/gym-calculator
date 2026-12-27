using GymCalculator.DataGenerator;
using GymCalculator.DataGenerator.Models;
using System.Text.Json;

namespace GymCalculator.Tests.Unit;

[Trait("Category", "Unit")]
public class GeneratorCommandTests
{
    [Fact]
    public void MalformedCommandsCannotTriggerTheConfiguredPowerliftingExport()
    {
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
            Assert.Equal(original, File.ReadAllText(manifest));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}

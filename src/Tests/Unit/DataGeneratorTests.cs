using System.Text.Json;
using System.Linq;
using System.Security.Cryptography;
using FluentAssertions;
using GymCalculator.DataGenerator.Models;
using GymCalculator.DataGenerator.Services;
using GymCalculator.Utilities;
using Xunit;

namespace GymCalculator.Tests.Unit
{
    [Trait("Category", "Unit")]
    public class DataGeneratorServiceTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly string _csvPath;
        private readonly string _outDir;

        public DataGeneratorServiceTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "GymCalcTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);

            _csvPath = Path.Combine(_tempDir, "test.csv");
            _outDir = Path.Combine(_tempDir, "out");
            Directory.CreateDirectory(_outDir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }

        private void WriteCsv(params string[] lines)
        {
            File.WriteAllText(_csvPath, string.Join(Environment.NewLine, lines));
        }

        private string GetFileForAge(int age)
        {
            var ageClass = AgeClassHelper.ToAgeClass(age);
            var normalized = ageClass.Replace("-", "_");
            return Path.Combine(_outDir, $"precomputed_{normalized}.json");
        }

        [Theory]
        [InlineData("openpowerlifting-2026-12-26-a3d94123.csv", "2026-12-26", "a3d94123")]
        [InlineData("openpowerlifting-2026-12-26.csv", "2026-12-26", null)]
        [InlineData("renamed.csv", null, null)]
        public void Manifest_Records_SourceVersion_And_ArtifactHashes(string sourceName, string? exportDate, string? revision)
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,25,M,90,Yes,raw,100,200,300,15,20",
                "2,25,M,91,Yes,raw,120,210,310,16,21",
                "3,25,M,,Yes,raw,130,220,320,17,22"
            );
            var source = Path.Combine(_tempDir, sourceName);
            File.Copy(_csvPath, source);

            new DataGeneratorService().GeneratePerAgeWithPercentiles(source, _outDir);

            var manifest = JsonSerializer.Deserialize<DatasetManifest>(
                File.ReadAllText(Path.Combine(_outDir, DatasetManifest.FileName)))!;
            manifest.SourceFileName.Should().Be(sourceName);
            var actualDate = manifest.SourceExportDate?.ToString("yyyy-MM-dd");
            actualDate.Should().Be(exportDate);
            manifest.SourceRevision.Should().Be(revision);
            manifest.SourceSha256.Should().Be(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))));
            manifest.RecordsRead.Should().Be(3);
            manifest.RecordsUsed.Should().Be(2);
            manifest.ExcludedRecords["Bodyweight"].Should().Be(1);

            var artifact = GetFileForAge(25);
            manifest.ArtifactSha256.Keys.Should().Equal(Path.GetFileName(artifact));
            manifest.ArtifactSha256[Path.GetFileName(artifact)].Should().Be(
                Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(artifact))));
        }

        [Fact]
        public void Global_PerSex_DotsWilks_DistinctArrays_And_Counts()
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,25,M,93,Yes,raw,100,200,300,15,20",
                "2,25,M,93,No,raw,50,150,250,12,18",
                "1,25,F,63,Yes,raw,60,120,180,10,16"
            );

            new DataGeneratorService().GeneratePerAgeWithPercentiles(_csvPath, _outDir);

            var file = GetFileForAge(25);
            File.Exists(file).Should().BeTrue();

            var root = JsonDocument.Parse(File.ReadAllText(file)).RootElement;
            var global = root.GetProperty("Global");

            var gm = global.GetProperty("M");
            gm.GetProperty("Count").GetInt32().Should().Be(2);

            var mdotsVals = gm.GetProperty("Dots").GetProperty("Values").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            var mdotsPcts = gm.GetProperty("Dots").GetProperty("Pcts").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            mdotsVals.Should().Equal(12.0, 15.0);
            mdotsPcts.Should().Equal(50.0, 100.0);

            var mWilksVals = gm.GetProperty("Wilks").GetProperty("Values").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            var mWilksPcts = gm.GetProperty("Wilks").GetProperty("Pcts").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            mWilksVals.Should().Equal(18.0, 20.0);
            mWilksPcts.Should().Equal(50.0, 100.0);

            var gf = global.GetProperty("F");
            gf.GetProperty("Count").GetInt32().Should().Be(1);
            gf.GetProperty("Dots").ValueKind.Should().Be(JsonValueKind.Null);
            gf.GetProperty("Wilks").ValueKind.Should().Be(JsonValueKind.Null);
        }

        [Fact]
        public void PerWeight_Sex_Tested_Equipment_DistinctCurves_And_PerMetricCounts()
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,25,M,93,Yes,raw,100,200,300,15,20",
                "2,25,M,93,Yes,raw,100,210,310,14,19",
                "3,25,M,93,Yes,single-ply,0,250,320,13,18"
            );

            new DataGeneratorService().GeneratePerAgeWithPercentiles(_csvPath, _outDir);

            var root = JsonDocument.Parse(File.ReadAllText(GetFileForAge(25))).RootElement;

            var wc93M = root.GetProperty("Sex").GetProperty("M")
                            .GetProperty("WeightClasses").GetProperty("93");

            var tested = wc93M.GetProperty("Tested");

            tested.GetProperty("Equipment").GetProperty("all")
                  .GetProperty("Count").GetInt32().Should().Be(3);

            var raw = tested.GetProperty("Equipment").GetProperty("raw");
            raw.GetProperty("Count").GetInt32().Should().Be(2);

            var rawBench = raw.GetProperty("Bench");
            rawBench.GetProperty("Count").GetInt32().Should().Be(2);
            rawBench.GetProperty("Values").EnumerateArray().Select(e => e.GetDouble())
                     .Should().Equal(100.0);
            rawBench.GetProperty("Pcts").EnumerateArray().Select(e => e.GetDouble())
                     .Should().Equal(100.0);
        }

        [Fact]
        public void MetricNull_When_LessThanTwoValid_InGroup()
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,25,M,83,Yes,raw,100,0,0,12,18",
                "2,25,M,83,Yes,raw,0,0,0,13,19"
            );

            new DataGeneratorService().GeneratePerAgeWithPercentiles(_csvPath, _outDir);

            var root = JsonDocument.Parse(File.ReadAllText(GetFileForAge(25))).RootElement;

            var wc83M = root.GetProperty("Sex").GetProperty("M")
                            .GetProperty("WeightClasses").GetProperty("83");

            var all = wc83M.GetProperty("Tested")
                           .GetProperty("Equipment")
                           .GetProperty("all");

            all.GetProperty("Bench").ValueKind.Should().Be(JsonValueKind.Null);
            all.GetProperty("Squat").ValueKind.Should().Be(JsonValueKind.Null);
            all.GetProperty("Deadlift").ValueKind.Should().Be(JsonValueKind.Null);
        }

        [Fact]
        public void TwoLifters_SameValue_Yields_SingleBreakpoint_With_Count2()
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,24,M,74,Yes,raw,150,0,0,12,18",
                "2,24,M,74,Yes,raw,150,0,0,13,19"
            );

            new DataGeneratorService().GeneratePerAgeWithPercentiles(_csvPath, _outDir);

            var root = JsonDocument.Parse(File.ReadAllText(GetFileForAge(24))).RootElement;

            var grp = root.GetProperty("Sex").GetProperty("M")
                          .GetProperty("WeightClasses").GetProperty("74")
                          .GetProperty("Tested")
                          .GetProperty("Equipment")
                          .GetProperty("raw");

            var bench = grp.GetProperty("Bench");
            bench.GetProperty("Count").GetInt32().Should().Be(2);
            bench.GetProperty("Values").EnumerateArray().Select(e => e.GetDouble())
                 .Should().Equal(150.0);
            bench.GetProperty("Pcts").EnumerateArray().Select(e => e.GetDouble())
                 .Should().Equal(100.0);
        }

        [Theory]
        [InlineData("M", "59", "66", "59")]
        [InlineData("M", "59.01", "66", "66")]
        [InlineData("M", "93", "100", "93")]
        [InlineData("M", "93.01", "100", "105")]
        [InlineData("M", "120", "120", "120")]
        [InlineData("M", "120.01", "120+", "120+")]
        [InlineData("M", "131.5", "120+", "120+")]
        [InlineData("F", "47", "52", "47")]
        [InlineData("F", "47.01", "52", "52")]
        [InlineData("F", "84", "84", "84")]
        [InlineData("F", "84.01", "84+", "84+")]
        [InlineData("F", "91.5", "84+", "84+")]
        [InlineData("M", "85", "", "93")]
        [InlineData("F", "60", "invalid", "63")]
        public void WeightClass_Uses_MeasuredBodyweight(string sex, string bodyweight, string recordedClass, string expectedClass)
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,WeightClassKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                $"1,25,{sex},{bodyweight},{recordedClass},Yes,raw,100,200,300,15,20"
            );

            new DataGeneratorService().GeneratePerAgeWithPercentiles(_csvPath, _outDir);

            using var document = JsonDocument.Parse(File.ReadAllText(GetFileForAge(25)));
            var classes = document.RootElement.GetProperty("Sex").GetProperty(sex).GetProperty("WeightClasses");

            classes.EnumerateObject().Select(c => c.Name).Should().Equal(expectedClass);
            classes.GetProperty(expectedClass).GetProperty("Tested").GetProperty("Equipment")
                   .GetProperty("all").GetProperty("Count").GetInt32().Should().Be(1);
        }

        [Fact]
        public void InvalidBodyweights_AreExcluded_EvenWithValidRecordedClass()
        {
            WriteCsv(
                "Place,Age,Sex,BodyweightKg,WeightClassKg,Tested,Equipment,Best3BenchKg,Best3SquatKg,Best3DeadliftKg,Dots,Wilks",
                "1,25,M,90,93,Yes,raw,100,200,300,15,20",
                "2,25,M,91,,Yes,raw,120,210,310,16,21",
                "3,25,M,,93,Yes,raw,130,220,320,17,22",
                "4,25,M,0,93,Yes,raw,140,230,330,18,23",
                "5,25,M,-1,93,Yes,raw,150,240,340,19,24",
                "6,25,M,NaN,93,Yes,raw,160,250,350,20,25",
                "7,25,M,Infinity,93,Yes,raw,170,260,360,21,26",
                "8,25,M,invalid,93,Yes,raw,180,270,370,22,27",
                "9,25,M,120+,120+,Yes,raw,190,280,380,23,28"
            );

            new DataGeneratorService().GeneratePerAgeWithPercentiles(_csvPath, _outDir);

            using var document = JsonDocument.Parse(File.ReadAllText(GetFileForAge(25)));
            var root = document.RootElement;
            var global = root.GetProperty("Global").GetProperty("M");
            global.GetProperty("Count").GetInt32().Should().Be(2);
            global.GetProperty("Dots").GetProperty("Count").GetInt32().Should().Be(2);
            global.GetProperty("Wilks").GetProperty("Count").GetInt32().Should().Be(2);

            var classes = root.GetProperty("Sex").GetProperty("M").GetProperty("WeightClasses");
            classes.EnumerateObject().Select(c => c.Name).Should().Equal("93");
            var bench = classes.GetProperty("93").GetProperty("Tested").GetProperty("Equipment")
                               .GetProperty("all").GetProperty("Bench");
            bench.GetProperty("Count").GetInt32().Should().Be(2);
            bench.GetProperty("Values").EnumerateArray().Select(e => e.GetDouble()).Should().Equal(100.0, 120.0);
        }
    }
}

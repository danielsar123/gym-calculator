using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using GymCalculator.DataGenerator.Military;
using GymCalculator.DataGenerator.Models;
using GymCalculator.DataGenerator.Repetitions;
using GymCalculator.DataGenerator.Survey;

namespace GymCalculator.DataGenerator.Services;

internal static class ReferenceGenerator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void WriteAll(string cdcDirectory, string destination) =>
        Stage(destination, root =>
        {
            var grip = Path.Combine(root, "GripStrength");
            int adults = GripGenerator.Generate(cdcDirectory, Path.Combine(grip, "grip-v1.json"));
            WriteManifest(grip, "GripStrength", surveyAdultCount: adults);

            var military = Path.Combine(root, "Military");
            MilitaryGenerator.Write(Path.Combine(military, "military-v1.json"));
            WriteManifest(military, "Military",
                "Basado en datos de la Agencia Estatal Boletín Oficial del Estado (https://www.boe.es).");

            WriteRepetitionFiles(Path.Combine(root, "Repetitions"));
        });

    public static void WriteRepetitions(string destination) => Stage(destination, WriteRepetitionFiles);

    private static void WriteRepetitionFiles(string directory)
    {
        RepetitionGenerator.Write(directory);
        WriteManifest(directory, "Repetitions");
    }

    private static void WriteManifest(string directory, string dataset, string? credit = null, int? surveyAdultCount = null)
    {
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
        {
            using var input = File.OpenRead(path);
            hashes.Add(Path.GetFileName(path), Convert.ToHexString(SHA256.HashData(input)));
        }

        var manifest = new { SchemaVersion = 1, Dataset = dataset, ArtifactSha256 = hashes, Credit = credit, SurveyAdultCount = surveyAdultCount };
        using var file = File.Open(Path.Combine(directory, DatasetManifest.FileName), FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(file, manifest, JsonOptions);
    }

    // Keep the final directory absent until every file and manifest is complete.
    private static void Stage(string destination, Action<string> generate)
    {
        var target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        if (Path.Exists(target)) throw new IOException($"Choose a new reference directory. {target} already exists.");

        var staging = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(target)!, $".references-{Guid.NewGuid():N}"));
        try
        {
            generate(staging.FullName);
            Directory.Move(staging.FullName, target);
        }
        catch
        {
            staging.Delete(recursive: true);
            throw;
        }
        Console.WriteLine($"Wrote reference files and checksums to {target}");
    }
}

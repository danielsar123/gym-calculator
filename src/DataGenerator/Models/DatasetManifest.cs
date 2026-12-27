namespace GymCalculator.DataGenerator.Models;

public sealed class DatasetManifest
{
    public const string FileName = "dataset-manifest.json";

    public int ManifestVersion { get; init; } = 1;
    public int MethodologyVersion { get; init; } = 1;
    public string Source { get; init; } = "OpenPowerlifting";
    public DateOnly? SourceExportDate { get; init; }
    public string? SourceRevision { get; init; }
    public required string SourceFileName { get; init; }
    public required string SourceSha256 { get; init; }
    public required DateTimeOffset GeneratedAtUtc { get; init; }
    public long RecordsRead { get; init; }
    public long RecordsUsed { get; init; }
    public required Dictionary<string, long> ExcludedRecords { get; init; }
    public required SortedDictionary<string, string> ArtifactSha256 { get; init; }
}

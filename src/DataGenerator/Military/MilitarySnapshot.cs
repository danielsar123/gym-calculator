namespace GymCalculator.DataGenerator.Military;

public sealed record MilitarySnapshot(string Version, DateOnly ReviewedUtc, Movement[] Movements, FitnessTest[] Tests);
public sealed record Movement(string Key, string Label, string Unit, string Protocol);
public sealed record FitnessTest(string Code, string Country, string Name, string Scope,
    string Credit, string Source, string Reuse, Target[][] Requirements);
public sealed record Target(string Key, decimal Male, decimal Female);

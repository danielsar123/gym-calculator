using System.Text.Json;

namespace GymCalculator.DataGenerator.Military;

public static class MilitaryGenerator
{
    // Each test requires all groups. Within one group any single target suffices.
    // Times in seconds. Timed performances are ceilings, all other targets are floors.
    public static MilitarySnapshot Create() => new("military-v1", new(2026, 12, 27),
    [
        new("run2", "2 km run", "time",
            "Flat, measured course. The British Army requires an 800 m warm-up first. Spain uses a standing start."),
        new("run24", "2.4 km run", "time",
            "Use a measured flat course or track. Keep the 1.5 mile result separate."),
        new("mile", "1.5 mile run", "time", "Use the full US distance, about 2,414 metres."),
        new("plank", "US forearm plank", "hold",
            "Use your Marine Corps test time. Hold a straight line on forearms and toes with elbows below shoulders."),
        new("pull", "Dead-hang pull-ups", "reps", "US recruit assessment. Count complete unassisted reps from a dead hang."),
        new("pushUS", "US push-ups", "reps", "Two minutes. At Parris Island, recruits try pull-ups first and may then use push-ups if needed."),
        new("pushNZ", "NZ press-ups", "reps", "Use your Army Induction Day count. The entry page gives no time limit for this event."),
        new("pushES", "Spanish push-ups", "reps",
            "Two minutes, legs together, chin touching a 10 cm pad, then full extension. One rest at the top is allowed."),
        new("plankES", "Spanish plank", "hold",
            "Forearms and toes fixed, elbows below shoulders, legs together and straight. A second form warning ends the test."),
        new("agility", "Spanish agility circuit", "seconds",
            "Use the official seated-start slalom, ball pickup and return sprint. Two attempts allowed. Drop hundredths of a second."),
        new("swim", "50 m pool swim", "time",
            "Brazilian Naval Academy. No aids or support. Goggles and cap allowed. At most three seconds at a turn."),
        new("throw", "Seated 4 kg throw", "m",
            "British Army medicine ball throw. Sit against a wall and enter the longest of three throws."),
        new("thigh", "Mid-thigh pull", "kg",
            "British Army dynamometer reading. Use the better of two five-second pulls at a fixed bar. A deadlift weight is not comparable.")
    ],
    [
        new("US", "United States", "Marine Corps · Initial Strength Test",
            "General recruit standard only. Designated occupations have separate requirements. Either upper-body threshold counts.",
            "U.S. Marine Corps, NAVMC 1200.1M · effective 1 October 2026",
            "https://www.marines.mil/Portals/1/Publications/NAVMC%201200.1M%20%28SECURED%29.pdf?ver=QvLxU3pzxGuEJ9nrIYZD5A%3D%3D#page=14", "https://www.law.cornell.edu/uscode/text/17/105",
            [[new("mile", 810, 900)], [new("plank", 40, 40)], [new("pull", 3, 1), new("pushUS", 34, 15)]]),
        new("GB", "United Kingdom", "British Army · Regular infantry",
            "Regular Infantry Soldier entry. Reserve and other roles have different standards. The thresholds are the same for both tables.",
            "Infantry Soldier, Ministry of Defence © Crown Copyright 2026",
            "https://jobs.army.mod.uk/roles/infantry/infantry-soldier/",
            "https://www.gov.uk/government/publications/report-and-impact-assessment-on-copyright-and-artificial-intelligence/report-on-copyright-and-artificial-intelligence",
            [[new("run2", 615, 615)], [new("throw", 3.1m, 3.1m)], [new("thigh", 76, 76)]]),
        new("NZ", "New Zealand", "Army · Induction Day",
            "Entry Fitness Level on Induction Day, after selection. Assessment Day uses a different test.",
            "New Zealand Defence Force, Defence Careers · Crown copyright",
            "https://www.defencecareers.mil.nz/army/how-do-i-join/the-joining-process/medical-and-health", "https://www.defencecareers.mil.nz/terms-and-conditions",
            [[new("run24", 720, 840)], [new("pushNZ", 15, 8)]]),
        new("ES", "Spain", "Armed Forces · Enlisted entry",
            "2026 Tropa y Marinería selection, appendix 4. All four events are required.",
            "BOE-A-2026-436 · 8 January 2026",
            "https://www.boe.es/diario_boe/txt.php?id=BOE-A-2026-436", "https://www.boe.es/informacion/aviso_legal/index.php",
            [[new("run2", 714, 778)], [new("plankES", 40, 40)], [new("pushES", 9, 5)], [new("agility", 15.4m, 17.1m)]]),
        new("BR", "Brazil", "Naval Academy · Entrance test",
            "CPAEN 2026, section 12. The pool swim and run are tested on separate, nonconsecutive days.",
            "Marinha do Brasil, CPAEN 2026 · amended notice",
            "https://www.inscricao.marinha.mil.br/marinha/home/upload/2026/Escola%20Naval%20%28CPAEN%29/Edital%20CPAEN%202026-005.pdf?id_file=10259#page=35", "https://www.planalto.gov.br/ccivil_03/leis/l9610.htm#art8",
            [[new("run24", 870, 960)], [new("swim", 90, 140)]])
    ]);

    public static void Validate(MilitarySnapshot snapshot)
    {
        if (snapshot.Version != "military-v1" || snapshot.Movements.Length != 13)
            throw new InvalidDataException("Unsupported or incomplete military reference.");
        var units = new Dictionary<string, string>();
        foreach (var item in snapshot.Movements)
        {
            if (!MatchesInput(item) || !units.TryAdd(item.Key, item.Unit) ||
                string.IsNullOrWhiteSpace(item.Label) || string.IsNullOrWhiteSpace(item.Protocol))
                throw new InvalidDataException("Each movement needs a unique key, matching unit, label and protocol.");
        }

        var countries = new HashSet<string>();
        var used = new HashSet<string>();
        foreach (var test in snapshot.Tests)
        {
            if (!countries.Add(test.Code) || !IsHttps(test.Source) || !IsHttps(test.Reuse) ||
                string.IsNullOrWhiteSpace(test.Credit) || test.Requirements.Length == 0)
                throw new InvalidDataException($"Invalid source or test definition for {test.Code}.");

            var local = new HashSet<string>();
            foreach (var group in test.Requirements)
            {
                if (group.Length == 0) throw new InvalidDataException("Empty requirement.");
                foreach (var target in group)
                {
                    if (!units.TryGetValue(target.Key, out var unit) || !local.Add(target.Key) ||
                        !ValidThreshold(unit, target.Male) || !ValidThreshold(unit, target.Female))
                        throw new InvalidDataException($"Invalid {target.Key} requirement for {test.Code}.");
                    used.Add(target.Key);
                }
            }
        }
        if (!used.SetEquals(units.Keys) || !countries.SetEquals(["US", "GB", "NZ", "ES", "BR"]))
            throw new InvalidDataException("Incomplete military reference.");
    }

    // Keep these keys and input precisions aligned with Gym Ranker's military form.
    private static bool MatchesInput(Movement item) => item.Key switch
    {
        "run2" or "run24" or "mile" or "swim" => item.Unit == "time",
        "plank" or "plankES" => item.Unit == "hold",
        "pull" or "pushUS" or "pushNZ" or "pushES" => item.Unit == "reps",
        "agility" => item.Unit == "seconds",
        "throw" => item.Unit == "m",
        "thigh" => item.Unit == "kg",
        _ => false
    };

    private static bool ValidThreshold(string unit, decimal value) => unit switch
    {
        "time" or "hold" => value is > 0 and <= 5999 && decimal.Truncate(value) == value,
        "reps" => value is > 0 and <= 999 && decimal.Truncate(value) == value,
        "seconds" => value is > 0 and <= 999.9m && decimal.Round(value, 1) == value,
        "m" or "kg" => value is > 0 and <= 999.99m && decimal.Round(value, 2) == value,
        _ => false
    };

    private static bool IsHttps(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var link) && link.Scheme == Uri.UriSchemeHttps;

    public static void Write(string path)
    {
        var snapshot = Create();
        Validate(snapshot);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var file = File.Open(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(file, snapshot, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine($"{snapshot.Version}: {snapshot.Tests.Length} tests, {snapshot.Movements.Length} measurements.");
    }
}

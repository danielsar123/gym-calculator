using System.Diagnostics;
using GymCalculator.DataGenerator.Services;
using Microsoft.Extensions.Configuration;

namespace GymCalculator.DataGenerator
{
    class Program
    {
        internal static int Main(string[] args)
        {
            // Named reference exports must never fall through to a configured CSV run.
            switch (args)
            {
                case ["references", var cdcDirectory, var root] when HasPath(cdcDirectory) && HasPath(root):
                    ReferenceGenerator.WriteAll(cdcDirectory, root);
                    return 0;
                case ["repetitions", var repetitionDirectory] when HasPath(repetitionDirectory):
                    ReferenceGenerator.WriteRepetitions(repetitionDirectory);
                    return 0;
                case ["grip", var directory, var gripPath] when HasPath(directory) && HasPath(gripPath):
                    Survey.GripGenerator.Generate(directory, gripPath);
                    return 0;
                case ["military", var militaryPath] when HasPath(militaryPath):
                    Military.MilitaryGenerator.Write(militaryPath);
                    return 0;
                case var _ when !IsCsvInvocation(args):
                    Console.Error.WriteLine("""
                        Use one of the following commands:
                          references <CDC directory> <new directory>
                          repetitions <new directory>
                          grip <CDC directory> <output.json>
                          military <output.json>
                          --input <csv> --output <directory>
                        """);
                    return 1;
            }

            // Build configuration (JSON first, then CLI overrides)
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddCommandLine(args)
                .Build();

            // Get settings from JSON
            var inputFromJson = config["DataGenerator:InputCsvPath"];
            var outputFromJson = config["DataGenerator:OutputDirectory"];

            // CLI overrides (highest priority)
            var inputPath = config["input"] ?? inputFromJson;
            var outputPath = config["output"] ?? outputFromJson;

            if (string.IsNullOrWhiteSpace(inputPath))
            {
                Console.Error.WriteLine("Input CSV path not provided. Use --input or appsettings.json.");
                return 1;
            }

            if (string.IsNullOrWhiteSpace(outputPath))
            {
                Console.Error.WriteLine("Output directory not provided. Use --output or appsettings.json.");
                return 1;
            }

            if (!File.Exists(inputPath))
            {
                Console.Error.WriteLine($"CSV not found at {inputPath}");
                return 1;
            }

            Directory.CreateDirectory(outputPath);

            Console.WriteLine($"Input CSV: {inputPath}");
            Console.WriteLine($"Output Dir: {outputPath}");

            var swTotal = Stopwatch.StartNew();

            var generator = new DataGeneratorService();
            generator.GeneratePerAgeWithPercentiles(inputPath, outputPath);

            Console.WriteLine($"Done in {swTotal.Elapsed.TotalSeconds:F1}s");
            return 0;
        }

        // AddCommandLine silently accepts unknown keys. Reject them before loading
        // configured CSV paths so a misspelled reference export cannot overwrite a snapshot.
        internal static bool IsCsvInvocation(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                int prefix = arg.StartsWith("--", StringComparison.Ordinal) ? 2 : arg.StartsWith('/') ? 1 : 0;
                int equals = arg.IndexOf('=');
                if (prefix == 0 && equals < 0) return false;
                string key = equals < 0 ? arg[prefix..] : arg[prefix..equals];
                if (key.ToLowerInvariant() is not ("input" or "output" or "datagenerator:inputcsvpath" or "datagenerator:outputdirectory"))
                    return false;
                if (equals >= 0)
                {
                    if (!HasPath(arg[(equals + 1)..])) return false;
                }
                else if (++i >= args.Length || !HasPath(args[i])) return false;
            }
            return true;
        }

        private static bool HasPath(string path) => !string.IsNullOrWhiteSpace(path) && !path.StartsWith('-');
    }
}

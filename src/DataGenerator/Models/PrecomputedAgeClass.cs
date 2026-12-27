namespace GymCalculator.DataGenerator.Models
{
    /// <summary>
    /// Top‐level file for one AgeClass.
    /// </summary>
    public class PrecomputedAgeClass
    {
        public required Dictionary<string, GlobalMetrics> Global { get; set; }
        public required Dictionary<string, SexNode> Sex { get; set; }
    }
}

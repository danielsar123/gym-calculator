namespace GymCalculator.DataGenerator.Models
{
    /// <summary>
    /// Under a given sex + weight class
    /// </summary>
    public class WeightClassMetrics
    {
        public required TestGroupMetrics Tested { get; set; }
        public required TestGroupMetrics Untested { get; set; }
    }
}

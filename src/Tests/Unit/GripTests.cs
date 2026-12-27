using GymCalculator.DataGenerator.Survey;
using static GymCalculator.DataGenerator.Survey.GripGenerator;

namespace GymCalculator.Tests.Unit;

[Trait("Category", "Unit")]
public class GripTests
{
    [Fact]
    public void SasMissingIsDifferentFromZero()
    {
        Assert.Null(CdcTable.Decode(Convert.FromHexString("2E00000000000000")));
        Assert.Equal(0d, CdcTable.Decode(new byte[8]));
        Assert.Equal(1d, CdcTable.Decode(Convert.FromHexString("4110000000000000")));
        Assert.Equal(-12.5, CdcTable.Decode(Convert.FromHexString("C1C8000000000000")));
        Assert.Throws<InvalidDataException>(() => new CdcTable(new byte[800], "MGX_G"));
    }

    [Fact]
    public void WeightAndTiesDetermineFirstQualifyingCut()
    {
        Exam exam = new(1, 1, 1, 25, "M");
        Reading[] rows = [new(exam, 10), new(exam, 20), new(exam with { Weight = 4 }, 20),
            new(exam, 30), new(exam, 40)];
        Assert.Equal(20, Quantile(rows, .75));
        Assert.Equal(30, Quantile(rows, .751));
        Assert.Throws<InvalidDataException>(() => Quantile([], .5));
    }

    [Fact]
    public void TaylorErrorIncludesDesignUnitsOutsideDomain()
    {
        Exam a = new(1, 1, 1, 25, "F"), b = new(2, 1, 1, 25, "F");
        Exam[] design = [a, a with { Psu = 2 }, b, b with { Psu = 2 }];
        Reading[] rows = [new(a, 10), new(b, 20)];
        Assert.Equal(Math.Sqrt(.125), CdfError(design, rows, 10), 10);
        Assert.Throws<InvalidDataException>(() => CdfError([a, b], rows, 10));
    }
}

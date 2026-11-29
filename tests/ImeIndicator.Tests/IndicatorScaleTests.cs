namespace ImeIndicator.Tests;

public class IndicatorScaleTests
{
    [Fact]
    public void Default_Is100Percent()
    {
        Assert.Equal(100, IndicatorScale.Default.Percent);
    }

    [Theory]
    [InlineData(100, 200)]
    [InlineData(200, 300)]
    [InlineData(300, 100)]
    public void Next_CyclesThrough100_200_300(int current, int expectedNext)
    {
        var scale = IndicatorScale.FromStored(current);

        Assert.Equal(expectedNext, scale.Next().Percent);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(200)]
    [InlineData(300)]
    public void FromStored_AllowedValue_IsKept(int stored)
    {
        Assert.Equal(stored, IndicatorScale.FromStored(stored).Percent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(150)]
    [InlineData(400)]
    [InlineData(-100)]
    public void FromStored_MissingOrDisallowedValue_FallsBackTo100(int? stored)
    {
        Assert.Equal(100, IndicatorScale.FromStored(stored).Percent);
    }
}

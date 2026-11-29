using System.Drawing;

namespace ImeIndicator.Tests;

public class IndicatorLayoutTests
{
    [Fact]
    public void GetPosition_PrimaryMonitorAtOrigin_CentersHorizontallyWithTopMargin()
    {
        var monitorBounds = new Rectangle(0, 0, 1920, 1080);

        var position = IndicatorLayout.GetPosition(monitorBounds, indicatorSize: 36, topMargin: 5);

        Assert.Equal(new Point(942, 5), position);
    }

    [Fact]
    public void GetPosition_SecondaryMonitorToTheRight_OffsetsByMonitorOrigin()
    {
        var monitorBounds = new Rectangle(1920, 0, 2560, 1440);

        var position = IndicatorLayout.GetPosition(monitorBounds, indicatorSize: 36, topMargin: 5);

        Assert.Equal(new Point(3182, 5), position);
    }

    // 한 변 = 26 × DPI 배율 × 인디케이터 배율, 위쪽 여백 = 2 × DPI 배율(인디케이터 배율 무관),
    // 글꼴 pt = 18 × 인디케이터 배율(pt는 그릴 때 Graphics.DpiY로 DPI가 반영되므로 DPI 배율은
    // 곱하지 않는다).
    [Theory]
    [InlineData(96, 100, 26, 2, 18f)]
    [InlineData(96, 200, 52, 2, 36f)]
    [InlineData(96, 300, 78, 2, 54f)]
    [InlineData(144, 100, 39, 3, 18f)]
    [InlineData(144, 300, 117, 3, 54f)]
    [InlineData(192, 200, 104, 4, 36f)]
    public void ComputeMetrics_AppliesDpiAndIndicatorScale(
        int dpi, int scalePercent, int expectedSizePx, int expectedTopMarginPx, float expectedFontSizePt)
    {
        var metrics = IndicatorLayout.ComputeMetrics(dpi, IndicatorScale.FromStored(scalePercent));

        Assert.Equal(expectedSizePx, metrics.SizePx);
        Assert.Equal(expectedTopMarginPx, metrics.TopMarginPx);
        Assert.Equal(expectedFontSizePt, metrics.FontSizePt);
    }

    // 인디케이터 배율이 바뀌면 바뀐 크기를 기준으로 다시 상단 중앙에 놓이고, 위쪽 여백은
    // 배율과 무관하게 그대로다.
    [Theory]
    [InlineData(100, 947)]
    [InlineData(200, 934)]
    [InlineData(300, 921)]
    public void ComputeMetricsThenGetPosition_RecentersForScaledSize(int scalePercent, int expectedX)
    {
        var monitorBounds = new Rectangle(0, 0, 1920, 1080);
        var metrics = IndicatorLayout.ComputeMetrics(96, IndicatorScale.FromStored(scalePercent));

        var position = IndicatorLayout.GetPosition(monitorBounds, metrics.SizePx, metrics.TopMarginPx);

        Assert.Equal(new Point(expectedX, 2), position);
    }
}

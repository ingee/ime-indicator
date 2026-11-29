namespace ImeIndicator;

// 인디케이터 한 개의 최종 크기 값. SizePx/TopMarginPx는 실제 픽셀, FontSizePt는 포인트 단위
// (그릴 때 Graphics.DpiY로 DPI가 반영된다).
internal readonly record struct IndicatorMetrics(int SizePx, int TopMarginPx, float FontSizePt);

internal static class IndicatorLayout
{
    public static Point GetPosition(Rectangle monitorBounds, int indicatorSize, int topMargin)
    {
        int x = monitorBounds.Left + ((monitorBounds.Width - indicatorSize) / 2);
        int y = monitorBounds.Top + topMargin;
        return new Point(x, y);
    }

    // 한 변 = 기본 크기 × DPI 배율 × 인디케이터 배율. 위쪽 여백은 인디케이터 배율과 무관하게
    // DPI 배율만 적용한다. 글꼴은 인디케이터 배율만 곱한다.
    public static IndicatorMetrics ComputeMetrics(int dpi, IndicatorScale scale)
    {
        int sizePx = DpiScaling.Scale(IndicatorSettings.IndicatorSizePx * scale.Percent / 100, dpi);
        int topMarginPx = DpiScaling.Scale(IndicatorSettings.TopMarginPx, dpi);
        float fontSizePt = (float)(IndicatorSettings.FontSizePt * scale.Factor);
        return new IndicatorMetrics(sizePx, topMarginPx, fontSizePt);
    }
}

namespace ImeIndicator;

// 인디케이터 배율(CONTEXT.md): 사용자가 인디케이터를 좌클릭해 고르는 크기 단계. 모니터마다
// 따로 정해지고 다음 실행까지 기억된다. DPI 배율과는 별개이며 둘이 함께 곱해진다.
// 허용값은 100/200/300%뿐이라 생성자를 막고 정해진 인스턴스만 쓴다.
internal sealed class IndicatorScale
{
    private static readonly IndicatorScale Percent100 = new(100);
    private static readonly IndicatorScale Percent200 = new(200);
    private static readonly IndicatorScale Percent300 = new(300);

    public static IndicatorScale Default => Percent100;

    public int Percent { get; }

    public double Factor => Percent / 100.0;

    private IndicatorScale(int percent)
    {
        Percent = percent;
    }

    // 100 → 200 → 300 → 100 순환.
    public IndicatorScale Next() => Percent switch
    {
        100 => Percent200,
        200 => Percent300,
        _ => Percent100,
    };

    // 저장소에서 읽은 값을 해석한다. 값이 없거나 허용값이 아니면 기본값(100%)으로 시작한다.
    public static IndicatorScale FromStored(int? stored) => stored switch
    {
        200 => Percent200,
        300 => Percent300,
        _ => Percent100,
    };

    public override string ToString() => $"{Percent}%";
}

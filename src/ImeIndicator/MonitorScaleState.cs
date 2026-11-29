namespace ImeIndicator;

// 인디케이터 한 개(=모니터 하나)의 현재 인디케이터 배율. 만들 때 저장소에서 불러오고, 좌클릭마다
// Advance()로 다음 단계로 넘어가며 즉시 저장한다. 식별 실패(monitorId == null)나 저장 실패여도
// 메모리상 배율은 바뀐다 — 저장 정책은 MonitorScaleStore가 맡는다.
internal sealed class MonitorScaleState
{
    private readonly string? _monitorId;
    private readonly MonitorScaleStore _store;

    public MonitorScaleState(string? monitorId, MonitorScaleStore store)
    {
        _monitorId = monitorId;
        _store = store;
        Current = store.Load(monitorId);
    }

    public IndicatorScale Current { get; private set; }

    public IndicatorScale Advance()
    {
        Current = Current.Next();
        _store.Save(_monitorId, Current);
        return Current;
    }
}

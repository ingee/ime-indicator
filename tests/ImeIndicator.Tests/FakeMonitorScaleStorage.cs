namespace ImeIndicator.Tests;

// 메모리 기반 IMonitorScaleStorage. ThrowOnAccess를 지정하면 읽기·쓰기 모두 그 예외를 던진다.
internal sealed class FakeMonitorScaleStorage : IMonitorScaleStorage
{
    public Dictionary<string, int> Values { get; } = new();
    public Exception? ThrowOnAccess { get; set; }

    public int? Read(string monitorId)
    {
        if (ThrowOnAccess is not null)
        {
            throw ThrowOnAccess;
        }
        return Values.TryGetValue(monitorId, out var value) ? value : null;
    }

    public void Write(string monitorId, int percent)
    {
        if (ThrowOnAccess is not null)
        {
            throw ThrowOnAccess;
        }
        Values[monitorId] = percent;
    }
}

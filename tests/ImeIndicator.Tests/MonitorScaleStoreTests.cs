namespace ImeIndicator.Tests;

public class MonitorScaleStoreTests
{
    private const string MonitorA = @"\\?\DISPLAY#DELD0E6#5&1a2b3c&0&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string MonitorB = @"\\?\DISPLAY#CRO2700#5&37c45e40&0&UID264#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    private sealed class FakeStorage : IMonitorScaleStorage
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

    [Fact]
    public void Load_StoredValue_ReturnsThatScale()
    {
        var storage = new FakeStorage();
        storage.Values[MonitorA] = 200;
        var store = new MonitorScaleStore(storage);

        Assert.Equal(200, store.Load(MonitorA).Percent);
    }

    [Fact]
    public void Load_UnknownMonitor_Returns100()
    {
        var store = new MonitorScaleStore(new FakeStorage());

        Assert.Equal(100, store.Load(MonitorA).Percent);
    }

    [Fact]
    public void Load_DisallowedStoredValue_Returns100()
    {
        var storage = new FakeStorage();
        storage.Values[MonitorA] = 150;
        var store = new MonitorScaleStore(storage);

        Assert.Equal(100, store.Load(MonitorA).Percent);
    }

    [Fact]
    public void Save_WritesPercentOnlyForThatMonitor()
    {
        var storage = new FakeStorage();
        storage.Values[MonitorB] = 300;
        var store = new MonitorScaleStore(storage);

        store.Save(MonitorA, IndicatorScale.FromStored(200));

        Assert.Equal(200, storage.Values[MonitorA]);
        Assert.Equal(300, storage.Values[MonitorB]);
    }

    // 식별자를 얻지 못한 모니터는 저장하지 않는다 — \\.\DISPLAY1 같은 대체 식별자로 엉뚱한
    // 모니터가 배율을 물려받는 것을 막기 위함(spec "모니터 식별").
    [Fact]
    public void Load_NullMonitorId_Returns100WithoutTouchingStorage()
    {
        var storage = new FakeStorage { ThrowOnAccess = new InvalidOperationException("must not be called") };
        var store = new MonitorScaleStore(storage);

        Assert.Equal(100, store.Load(null).Percent);
    }

    [Fact]
    public void Save_NullMonitorId_DoesNotWrite()
    {
        var storage = new FakeStorage { ThrowOnAccess = new InvalidOperationException("must not be called") };
        var store = new MonitorScaleStore(storage);

        store.Save(null, IndicatorScale.FromStored(300));

        Assert.Empty(storage.Values);
    }

    // 저장소 접근에 실패해도 인디케이터는 계속 동작해야 한다(spec "저장 방식").
    public static TheoryData<Exception> StorageFailures => new()
    {
        new IOException(),
        new UnauthorizedAccessException(),
        new System.Security.SecurityException(),
    };

    [Theory]
    [MemberData(nameof(StorageFailures))]
    public void Load_StorageFailure_Returns100(Exception failure)
    {
        var store = new MonitorScaleStore(new FakeStorage { ThrowOnAccess = failure });

        Assert.Equal(100, store.Load(MonitorA).Percent);
    }

    [Theory]
    [MemberData(nameof(StorageFailures))]
    public void Save_StorageFailure_DoesNotThrow(Exception failure)
    {
        var store = new MonitorScaleStore(new FakeStorage { ThrowOnAccess = failure });

        var thrown = Record.Exception(() => store.Save(MonitorA, IndicatorScale.FromStored(200)));

        Assert.Null(thrown);
    }
}

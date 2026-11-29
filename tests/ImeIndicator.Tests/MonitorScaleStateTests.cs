namespace ImeIndicator.Tests;

public class MonitorScaleStateTests
{
    private const string MonitorA = @"\\?\DISPLAY#DELD0E6#8&566dcac&0&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    [Fact]
    public void Constructor_LoadsStoredScale()
    {
        var storage = new FakeMonitorScaleStorage();
        storage.Values[MonitorA] = 300;

        var state = new MonitorScaleState(MonitorA, new MonitorScaleStore(storage));

        Assert.Equal(300, state.Current.Percent);
    }

    [Fact]
    public void Advance_CyclesAndPersistsEachStep()
    {
        var storage = new FakeMonitorScaleStorage();
        var state = new MonitorScaleState(MonitorA, new MonitorScaleStore(storage));

        Assert.Equal(200, state.Advance().Percent);
        Assert.Equal(200, storage.Values[MonitorA]);

        Assert.Equal(300, state.Advance().Percent);
        Assert.Equal(300, storage.Values[MonitorA]);

        Assert.Equal(100, state.Advance().Percent);
        Assert.Equal(100, storage.Values[MonitorA]);
        Assert.Equal(100, state.Current.Percent);
    }

    // 식별 실패한 모니터: 클릭하면 크기는 바뀌지만(메모리) 저장은 하지 않는다.
    [Fact]
    public void Advance_NullMonitorId_ChangesInMemoryWithoutPersisting()
    {
        var storage = new FakeMonitorScaleStorage();
        var state = new MonitorScaleState(null, new MonitorScaleStore(storage));

        state.Advance();
        state.Advance();

        Assert.Equal(300, state.Current.Percent);
        Assert.Empty(storage.Values);
    }

    // 저장 실패해도 메모리상 배율은 바뀐 값으로 유지된다.
    [Fact]
    public void Advance_StorageFailure_StillChangesInMemory()
    {
        var storage = new FakeMonitorScaleStorage { ThrowOnAccess = new IOException() };
        var state = new MonitorScaleState(MonitorA, new MonitorScaleStore(storage));

        state.Advance();

        Assert.Equal(200, state.Current.Percent);
    }
}

using System.Windows.Forms;
using Xunit.Abstractions;

namespace ImeIndicator.Tests;

public class MonitorIdentityTests
{
    private readonly ITestOutputHelper _output;

    public MonitorIdentityTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string PathDell = @"\\?\DISPLAY#DELD0E6#8&566dcac&0&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string PathCro = @"\\?\DISPLAY#CRO2700#5&37c45e40&0&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string PathGeneric = @"\\?\DISPLAY#OOO0000#5&37c45e40&0&UID264#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    private static readonly DisplayTarget[] ThreeMonitors =
    {
        new(@"\\.\DISPLAY1", PathCro),
        new(@"\\.\DISPLAY2", PathGeneric),
        new(@"\\.\DISPLAY6", PathDell),
    };

    [Theory]
    [InlineData(@"\\.\DISPLAY1", PathCro)]
    [InlineData(@"\\.\DISPLAY2", PathGeneric)]
    [InlineData(@"\\.\DISPLAY6", PathDell)]
    public void Resolve_MatchesScreenBySourceGdiName(string screenDeviceName, string expectedId)
    {
        Assert.Equal(expectedId, MonitorIdentity.Resolve(screenDeviceName, ThreeMonitors));
    }

    [Fact]
    public void Resolve_GdiNameComparisonIgnoresCase()
    {
        Assert.Equal(PathCro, MonitorIdentity.Resolve(@"\\.\display1", ThreeMonitors));
    }

    [Fact]
    public void Resolve_NoMatchingSource_ReturnsNull()
    {
        Assert.Null(MonitorIdentity.Resolve(@"\\.\DISPLAY9", ThreeMonitors));
    }

    [Fact]
    public void Resolve_NoTargets_ReturnsNull()
    {
        Assert.Null(MonitorIdentity.Resolve(@"\\.\DISPLAY1", Array.Empty<DisplayTarget>()));
    }

    // 복제 모드처럼 한 source에 target이 여러 개면 첫 번째 target을 쓴다(spec "모니터 식별").
    [Fact]
    public void Resolve_CloneModeMultipleTargets_ReturnsFirst()
    {
        var targets = new DisplayTarget[]
        {
            new(@"\\.\DISPLAY1", PathCro),
            new(@"\\.\DISPLAY1", PathGeneric),
        };

        Assert.Equal(PathCro, MonitorIdentity.Resolve(@"\\.\DISPLAY1", targets));
    }

    // 경로를 얻지 못한 target(빈 값)은 식별자로 쓰지 않는다 — 같은 source의 다음 target이
    // 있으면 그것을, 없으면 null(=저장하지 않음).
    [Fact]
    public void Resolve_EmptyPath_SkipsToNextTargetOrNull()
    {
        var onlyEmpty = new DisplayTarget[] { new(@"\\.\DISPLAY1", "") };
        var emptyThenValid = new DisplayTarget[] { new(@"\\.\DISPLAY1", " "), new(@"\\.\DISPLAY1", PathCro) };

        Assert.Null(MonitorIdentity.Resolve(@"\\.\DISPLAY1", onlyEmpty));
        Assert.Equal(PathCro, MonitorIdentity.Resolve(@"\\.\DISPLAY1", emptyThenValid));
    }

    // 실제 QueryDisplayConfig 스모크 테스트: 이 PC의 활성 화면 모두가 monitorDevicePath 형식의
    // 식별자로 매칭돼야 한다.
    [Fact]
    public void QueryActiveTargets_OnThisMachine_ResolvesEveryScreen()
    {
        var targets = MonitorIdentity.QueryActiveTargets();

        Assert.NotEmpty(targets);
        foreach (var screen in Screen.AllScreens)
        {
            var id = MonitorIdentity.Resolve(screen.DeviceName, targets);
            _output.WriteLine($"{screen.DeviceName} {screen.Bounds} -> {id ?? "(null)"}");
            Assert.NotNull(id);
            Assert.StartsWith(@"\\?\DISPLAY#", id);
        }
    }
}

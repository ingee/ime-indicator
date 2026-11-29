using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ImeIndicator;

internal sealed class IndicatorForm : Form
{
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private Font _font;
    private readonly Rectangle _monitorBounds;
    private readonly IndicatorStateStore _stateStore;
    private readonly MonitorScaleState _scaleState;
    private readonly ContextMenuStrip _exitMenu;
    private string _text = string.Empty;
    private int _currentDpi;

    // 좌버튼이 "메뉴가 닫혀 있을 때" 이 창 위에서 눌렸는지. 메뉴를 닫으려고 누른 클릭이
    // 인디케이터 배율을 넘기지 않게 한다.
    private bool _leftButtonArmed;

    // 델리게이트를 필드로 들고 있지 않으면 GC가 수거해서 네이티브 콜백이 끊길 수 있다.
    private readonly WinEventProc _foregroundChangedCallback;
    private IntPtr _foregroundHook;

    // monitorBounds: 이 인디케이터가 속한 모니터의 화면 좌표. initialDpi: 그 모니터의 최초 DPI
    // (IndicatorSettings의 크기값은 96 DPI/100% 배율 기준이라 여기서 실제 DPI로 스케일한다).
    // stateStore: 모든 모니터의 인디케이터가 공유하는 단일 상태 저장소.
    // scaleState: 이 모니터 전용 인디케이터 배율(모니터마다 따로 저장·복원).
    public IndicatorForm(Rectangle monitorBounds, int initialDpi, IndicatorStateStore stateStore, MonitorScaleState scaleState)
    {
        _monitorBounds = monitorBounds;
        _stateStore = stateStore;
        _scaleState = scaleState;

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;

        // 빠르게 두 번 눌러도 더블클릭으로 묶지 않고 각각 한 단계씩 넘어가게 한다.
        SetStyle(ControlStyles.StandardDoubleClick, false);

        _font = CreateFont(IndicatorSettings.FontSizePt);

        _foregroundChangedCallback = OnForegroundWindowChanged;

        ApplyDpiScaledLayout(initialDpi);

        ApplyAppearance(IndicatorAppearance.For(_stateStore.Current));
        _stateStore.Changed += OnStateChanged;

        // 종료 메뉴 — 실행/종료를 반복하며 테스트할 때 작업 관리자를 쓰지 않아도 되게 한다.
        // 우클릭으로만 연다(좌클릭 열기 + 토글 로직은 시도해봤으나, 이 창이 WS_EX_NOACTIVATE라
        // 우리가 직접 짠 마우스 이벤트 처리가 WinForms의 ToolStrip 내부 상태와 어긋나 메뉴가
        // 안 닫히는 경우가 있었다 — 단순하게 표준 우클릭 처리(ContextMenuStrip 속성 지정)만
        // 쓴다).
        _exitMenu = new ContextMenuStrip();
        _exitMenu.Items.Add("종료", null, (_, _) => Application.Exit());
        ContextMenuStrip = _exitMenu;
    }

    private void OnStateChanged(ImeState state) => ApplyAppearance(IndicatorAppearance.For(state));

    private static Font CreateFont(float sizePt) => new(
        IndicatorSettings.FontFamilyName,
        sizePt,
        IndicatorSettings.FontBold ? FontStyle.Bold : FontStyle.Regular);

    // 크기/여백/글꼴을 주어진 DPI와 이 모니터의 인디케이터 배율로 계산해 적용하고, 바뀐 크기
    // 기준으로 다시 상단 중앙에 놓는다.
    private void ApplyDpiScaledLayout(int dpi)
    {
        _currentDpi = dpi;
        var metrics = IndicatorLayout.ComputeMetrics(dpi, _scaleState.Current);

        if (_font.SizeInPoints != metrics.FontSizePt)
        {
            var oldFont = _font;
            _font = CreateFont(metrics.FontSizePt);
            oldFont.Dispose();
        }

        ClientSize = new Size(metrics.SizePx, metrics.SizePx);
        Location = IndicatorLayout.GetPosition(_monitorBounds, metrics.SizePx, metrics.TopMarginPx);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _leftButtonArmed = !_exitMenu.Visible;
        }
    }

    // 좌버튼을 뗄 때마다(창 안에서 눌렀다 뗀 경우만) 이 모니터의 인디케이터 배율을 한 단계
    // 넘기고 즉시 저장한 뒤 다시 배치한다. 우클릭은 ContextMenuStrip이 처리하므로 여기서 무시한다.
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !_leftButtonArmed)
        {
            return;
        }
        _leftButtonArmed = false;

        if (!ClientRectangle.Contains(e.Location))
        {
            return;
        }

        _scaleState.Advance();
        ApplyDpiScaledLayout(_currentDpi);
        Invalidate();
    }

    // 창 생성 중 발생하는 WM_DPICHANGED 연쇄는 값이 불안정하게 널뛰는 것이 실측으로 확인됐다
    // (예: 정사각형이 32x47처럼 깨짐). 그 이벤트에 반응하는 대신, 앱 시작이 완전히 끝난 뒤
    // Program.cs가 이 메서드를 한 번 호출해 우리가 직접 조회한 신뢰할 수 있는 DPI로 재보정한다.
    internal void RefreshLayoutForCurrentMonitor()
    {
        int dpi = NativeMethods.GetDpiForBounds(_monitorBounds);
        ApplyDpiScaledLayout(dpi);

        // 크기가 이전과 같으면 WinForms가 리사이즈로 보지 않아 다시 그리지 않을 수 있다.
        // 최초 페인트가 DPI 컨텍스트가 아직 불안정하던 시점에 일어났을 수 있으므로 항상
        // 다시 그리게 강제한다.
        Invalidate();
    }

    // Win+Shift+S 캡처 오버레이 같은 시스템 UI가 뜨면 다른 앱의 topmost 상태가 풀리는 경우가
    // 있다(Windows 자체 동작). 포그라운드 창이 바뀔 때마다 이벤트로 통지받아 topmost를 다시
    // 걸어준다 — 주기적으로 재확인하는 타이머 폴링이 아니라 OS 이벤트 구독이다.
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        _foregroundHook = NativeMethods.SetWinEventHook(
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero,
            _foregroundChangedCallback,
            0,
            0,
            NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_foregroundHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_foregroundHook);
            _foregroundHook = IntPtr.Zero;
        }

        _stateStore.Changed -= OnStateChanged;

        base.OnHandleDestroyed(e);
    }

    private void OnForegroundWindowChanged(
        IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        NativeMethods.SetWindowPos(
            Handle,
            NativeMethods.HWND_TOPMOST,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);

        // 다른 창을 클릭해도 종료 메뉴가 안 닫고 남아있는 문제가 실측으로 확인됐다(우클릭
        // 전용으로 단순화한 뒤에도 재현 — ContextMenuStrip의 기본 "바깥 클릭 시 자동 닫힘"이
        // 이 앱에서는 동작하지 않는다). 이미 있던 포커스 전환 이벤트를 재사용해 직접 닫는다 —
        // 새로 전면에 온 창이 메뉴 자신이 아닐 때만(메뉴가 뜨는 순간 스스로 전면에 오는
        // 경우까지 닫아버리지 않도록).
        if (_exitMenu.Visible && hwnd != _exitMenu.Handle)
        {
            _exitMenu.Close();
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var createParams = base.CreateParams;
            createParams.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return createParams;
        }
    }

    internal void ApplyAppearance(IndicatorAppearance appearance)
    {
        BackColor = appearance.BackColor;
        _text = appearance.Text;
        Invalidate();
    }

    // Label.TextAlign 등 GDI의 기본 중앙 정렬은 폰트의 줄 높이(ascent+descent) 기준이라,
    // "한"처럼 위아래로 꽉 찬 글자와 "A"처럼 descender가 없는 짧은 글자가 같은 폰트 안에서
    // 서로 다른 위치에 놓여 보인다. 실제 잉크 영역(ink bounds)을 측정해 그 영역 자체를
    // 클라이언트 사각형 중앙에 맞춘다.
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (string.IsNullOrEmpty(_text))
        {
            return;
        }

        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        float emSizeInPixels = _font.SizeInPoints * graphics.DpiY / 72f;

        using var path = new GraphicsPath();
        path.AddString(_text, _font.FontFamily, (int)_font.Style, emSizeInPixels, PointF.Empty, StringFormat.GenericTypographic);

        var inkBounds = path.GetBounds();
        float dx = ((ClientSize.Width - inkBounds.Width) / 2f) - inkBounds.X;
        float dy = ((ClientSize.Height - inkBounds.Height) / 2f) - inkBounds.Y;

        using var offset = new Matrix();
        offset.Translate(dx, dy);
        path.Transform(offset);

        using var brush = new SolidBrush(IndicatorSettings.TextColor);
        graphics.FillPath(brush, path);
    }
}

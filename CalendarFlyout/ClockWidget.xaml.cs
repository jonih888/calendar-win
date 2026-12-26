using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace CalendarFlyout;

/// <summary>
/// Компактный виджет часов с секундами (аналог таскбар-часов Calendar Flyout).
/// Клик — открывает/закрывает flyout-календарь; правый клик — меню.
/// </summary>
public partial class ClockWidget : Window
{
    private readonly DispatcherTimer _timer;
    private FlyoutWindow? _flyout;

    /// <summary>Момент последнего скрытия flyout по потере фокуса.</summary>
    private static DateTime _flyoutHiddenAt = DateTime.MinValue;

    internal static void NoteFlyoutHidden() => _flyoutHiddenAt = DateTime.Now;

    public ClockWidget()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => UpdateTime();
        _timer.Start();

        Loaded += (_, _) => PositionBottomRight();
        UpdateTime();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // Виджет не должен забирать фокус при клике (WS_EX_NOACTIVATE): иначе открытый
        // flyout получал бы Deactivated от собственного закрытия и гонка событий ломала toggle.
        var hwnd = new WindowInteropHelper(this).Handle;
        SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE);
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    private void UpdateTime()
    {
        var now = DateTime.Now;
        TimeText.Text = now.ToString("HH:mm:ss");
        DateText.Text = Ru.ShortDate(now);
    }

    private void PositionBottomRight()
    {
        var wa = SystemParameters.WorkArea;
        Left = wa.Right - ActualWidth - 12;
        Top = wa.Bottom - ActualHeight - 12;
    }

    private void OnWidgetClick(object sender, MouseButtonEventArgs e)
    {
        ToggleFlyout();
    }

    private void OnMenuCalendar(object sender, RoutedEventArgs e) => ShowFlyout();

    private void OnMenuExit(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void ToggleFlyout()
    {
        if (_flyout is { IsVisible: true })
        {
            _flyout.Hide();
            return;
        }

        // Клик по виджету при открытом flyout: система закрывает flyout по потере
        // фокуса за пару десятков миллисекунд до MouseLeftButtonUp. Без этой проверки
        // обработчик тут же открыл бы его заново — окно «не закрывалось».
        if ((DateTime.Now - _flyoutHiddenAt).TotalMilliseconds < 300)
            return;

        ShowFlyout();
    }

    private void ShowFlyout()
    {
        _flyout ??= new FlyoutWindow();
        _flyout.ShowAt(this);
    }
}
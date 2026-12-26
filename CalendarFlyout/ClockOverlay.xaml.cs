using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace CalendarFlyout;

/// <summary>
/// Полностью прозрачное окно-«ловушка» поверх часов панели задач.
/// Системные часы остаются видимы, но клик по ним открывает наш flyout-календарь.
/// </summary>
public partial class ClockOverlay : Window
{
    private FlyoutWindow? _flyout;

    public ClockOverlay() => InitializeComponent();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Не забираем фокус при клике (WS_EX_NOACTIVATE) — иначе открытый flyout
        // получал бы Deactivated и гонка событий ломала бы переключение.
        var hwnd = new WindowInteropHelper(this).Handle;
        SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE);

        // Панель задач (explorer) тоже topmost и периодически переопределяет свой
        // Z-порядок поверх нас. Явно возвращаем оверлей на вершину topmost-полосы.
        ReassertTopmost();
    }

    private const int HWND_TOPMOST = -1;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;

    /// <summary>Поднимает оверлей на вершину topmost-полосы Z-порядка.</summary>
    public void ReassertTopmost()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            SetWindowPos(hwnd, (IntPtr)HWND_TOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int X, int Y, int cx, int cy, uint uFlags);

    public bool IsFlyoutOpen => _flyout is { IsVisible: true };

    /// <summary>
    /// Сколько DIP правой части часов оставить uncovered: клик по свободному правому краю
    /// проходит сквозь оверлей в панель задач и открывает родной центр уведомлений Windows.
    /// </summary>
    private const double NotifFreeRightDip = 20;

    /// <summary>
    /// Размещает оверлей поверх часов панели задач (в DIP-координатах), оставляя
    /// правый край свободным для родного центра уведомлений.
    /// </summary>
    public void SetRect(Rect dipRect)
    {
        Left = dipRect.Left;
        Top = dipRect.Top;
        Height = dipRect.Height;
        // Кроем только левую часть часов; правый край остаётся кликабельным для Windows.
        Width = Math.Max(8, dipRect.Width - NotifFreeRightDip);
    }

    internal void ToggleFlyout()
    {
        if (_flyout is { IsVisible: true })
        {
            _flyout.Hide();
            return;
        }

        // Клик по оверлею при только что закрытом flyout: система скрывает flyout по
        // потере фокуса за пару десятков миллисекунд до MouseLeftButtonUp. Без этой
        // проверки обработчик тут же открыл бы его заново — «окно не закрывалось».
        if (_flyout?.RecentlyHidden == true)
            return;

        ShowFlyout();
    }

    private void ShowFlyout()
    {
        _flyout ??= new FlyoutWindow();

        if (IsVisible)
            _flyout.ShowAt(Left + Width, Top + Height);
        else
            _flyout.ShowAt(SystemParameters.WorkArea.Right, SystemParameters.WorkArea.Bottom);
    }

    private void OnOverlayClick(object sender, MouseButtonEventArgs e) => ToggleFlyout();

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
}
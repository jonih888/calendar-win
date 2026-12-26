using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace CalendarFlyout;

public partial class App : Application
{
    private static Mutex? _mutex;
    private ClockOverlay? _overlay;
    private TrayHost? _tray;
    private DispatcherTimer? _watchTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, @"Local\CalendarFlyout_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);

        // Невидимая «ловушка» поверх часов панели задач: клик по системным часам
        // открывает наш flyout-календарь. Отдельных часов больше нет — дублирования нет.
        _overlay = new ClockOverlay();
        _overlay.Show();

        _tray = new TrayHost(
            onToggle: () => _overlay.ToggleFlyout(),
            onExit: Shutdown,
            isFlyoutOpen: () => _overlay.IsFlyoutOpen);

        // Позиция часов может меняться (перестройка панели, смена разрешения,
        // ширина текста времени). Периодически переопределяем Rect.
        _watchTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _watchTimer.Tick += (_, _) => RepositionOverlay();
        _watchTimer.Start();
        RepositionOverlay();

        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => RepositionOverlay();
    }

    private void RepositionOverlay()
    {
        if (_overlay is null)
            return;

        if (TaskbarClockLocator.TryLocate(_overlay, out var rect))
        {
            _overlay.SetRect(rect);
            if (!_overlay.IsVisible)
                _overlay.Show();
            // Панель задач может снова перекрыть оверлей — возвращаем на вершину.
            _overlay.ReassertTopmost();
        }
        else
        {
            // Часы не найдены (например, панель перестроена) — прячем оверлей,
            // чтобы случайно не перекрыть соседние кнопки трея. Календарь
            // остаётся доступным через трей-иконку.
            if (_overlay.IsVisible)
                _overlay.Hide();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
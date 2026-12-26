using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;

namespace CalendarFlyout;

/// <summary>
/// Находит кнопку часов на панели задач (Shell_TrayWnd) через UI Automation
/// и отдаёт её прямоугольник в DIP-координатах окна.
/// </summary>
internal static class TaskbarClockLocator
{
    // В имени кнопки часов есть время: «Часы 9:08 …» / «Clock 9:08 AM …» и т.п.
    private static readonly Regex TimeInName = new(@"\d{1,2}:\d{2}", RegexOptions.Compiled);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? windowTitle);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    /// <summary>
    /// Пытается найти часы панели задач. В случае успеха <paramref name="dipRect"/> —
    /// прямоугольник в координатах DIP (пикселей 96 dpi) текущего окна.
    /// </summary>
    public static bool TryLocate(Window window, out Rect dipRect)
    {
        dipRect = default;

        var tray = FindWindow("Shell_TrayWnd", null);
        if (tray == IntPtr.Zero || !GetWindowRect(tray, out var trayRect))
            return false;

        try
        {
            var root = AutomationElement.FromHandle(tray);
            var buttons = root.FindAll(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));

            // Часы — самая правая кнопка с временем в имени (правая часть панели).
            AutomationElement? best = null;
            var bestRight = double.NegativeInfinity;

            foreach (AutomationElement button in buttons)
            {
                var name = button.Current.Name;
                if (string.IsNullOrEmpty(name) || !TimeInName.IsMatch(name))
                    continue;

                var r = button.Current.BoundingRectangle;
                if (r.Width <= 0 || r.Height <= 0)
                    continue;

                // Отбрасываем элементы левой половины панели (иконки приложений и т.п.).
                if (r.Left < trayRect.Right - 700)
                    continue;

                if (r.Right > bestRight)
                {
                    bestRight = r.Right;
                    best = button;
                }
            }

            if (best is null)
                return false;

            var br = best.Current.BoundingRectangle;
            dipRect = ToDip(window, br.Left, br.Top, br.Width, br.Height);
            return dipRect.Width > 4 && dipRect.Height > 4;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Физические пиксели экрана → DIP-координаты окна.</summary>
    private static Rect ToDip(Window window, double left, double top, double width, double height)
    {
        var source = PresentationSource.FromVisual(window);
        var transform = source?.CompositionTarget?.TransformFromDevice;

        if (transform is not null)
        {
            var m = transform.Value;
            var p1 = m.Transform(new Point(left, top));
            var p2 = m.Transform(new Point(left + width, top + height));
            return new Rect(p1.X, p1.Y, Math.Max(0, p2.X - p1.X), Math.Max(0, p2.Y - p1.Y));
        }

        var dpi = VisualTreeHelper.GetDpi(window);
        return new Rect(
            left / dpi.DpiScaleX,
            top / dpi.DpiScaleY,
            width / dpi.DpiScaleX,
            height / dpi.DpiScaleY);
    }
}
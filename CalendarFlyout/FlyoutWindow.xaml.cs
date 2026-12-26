using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace CalendarFlyout;

/// <summary>
/// Flyout-календарь в духе KDE Plasma: сетка месяца, выбор дня, навигация.
/// Закрывается при потере фокуса или по Escape.
/// </summary>
public partial class FlyoutWindow : Window
{
    private const double ShadowPad = 12; // Margin вокруг панели под тень

    private DateTime _displayed; // первый день отображаемого месяца
    private DateTime _selected;
    private double _anchorRight;
    private double _anchorBottom;
    private DateTime _hiddenAt = DateTime.MinValue;
    private bool _pendingPosition;

    public FlyoutWindow()
    {
        InitializeComponent();

        _displayed = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _selected = DateTime.Today;

        Deactivated += (_, _) =>
        {
            _hiddenAt = DateTime.Now;
            Hide();
        };

        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>Flyout только что скрыли по потере фокуса (защита от гонки toggle).</summary>
    internal bool RecentlyHidden => (DateTime.Now - _hiddenAt).TotalMilliseconds < 350;

    /// <summary>
    /// Показывает flyout непосредственно над точкой якоря: правый нижний угол панели
    /// выравнивается по (<paramref name="anchorRight"/>, <paramref name="anchorBottom"/>),
    /// например по правому нижнему углу часов панели задач.
    /// </summary>
    public void ShowAt(double anchorRight, double anchorBottom)
    {
        _anchorRight = anchorRight;
        _anchorBottom = anchorBottom;
        _pendingPosition = true;
        Opacity = 0; // до точной позиции — невидим, чтобы не было «вспышки»

        Rebuild();
        UpdateFooter();

        var wa = SystemParameters.WorkArea;

        // Приблизительная позиция до первого рендера; точная — в OnContentRendered.
        Top = Math.Clamp(anchorBottom - 420, wa.Top + 8, Math.Max(wa.Top + 8, wa.Bottom - 8));
        Left = Math.Clamp(
            anchorRight - Width + ShadowPad,
            wa.Left + 8,
            Math.Max(wa.Left + 8, wa.Right - Width - 8));

        Show();
        Activate();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (!_pendingPosition)
            return;
        _pendingPosition = false;

        var wa = SystemParameters.WorkArea;
        double h = ActualHeight;
        double w = ActualWidth;

        // Низ панели — на 8 px выше якоря (верха часов панели задач).
        double top = _anchorBottom - 8 - h + ShadowPad;
        if (top < wa.Top + 8)
            top = Math.Min(_anchorBottom + 8, wa.Bottom - h - 8); // нет места сверху — показываем снизу

        // Правый край панели — по правому краю якоря.
        double left = _anchorRight - w + ShadowPad;
        left = Math.Clamp(left, wa.Left + 8, Math.Max(wa.Left + 8, wa.Right - w - 8));

        Left = left;
        Top = top;

        // Плавное появление.
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)));
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _hiddenAt = DateTime.Now;
            Hide();
            e.Handled = true;
        }
    }

    private void OnPrevMonth(object sender, RoutedEventArgs e)
    {
        _displayed = _displayed.AddMonths(-1);
        Rebuild();
    }

    private void OnNextMonth(object sender, RoutedEventArgs e)
    {
        _displayed = _displayed.AddMonths(1);
        Rebuild();
    }

    private void OnToday(object sender, RoutedEventArgs e)
    {
        _displayed = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _selected = DateTime.Today;
        Rebuild();
        UpdateFooter();
    }

    private void SelectDay(DateTime date)
    {
        _selected = date;
        if (date.Year != _displayed.Year || date.Month != _displayed.Month)
            _displayed = new DateTime(date.Year, date.Month, 1);
        Rebuild();
        UpdateFooter();
    }

    private void Rebuild()
    {
        MonthTitle.Text = Capitalize(Ru.MonthYear(_displayed.Year, _displayed.Month));

        DaysGrid.Children.Clear();
        var today = DateTime.Today;

        var accent = (Brush)FindResource("AccentBrush");
        var dim = (Brush)FindResource("TextDimBrush");

        foreach (var cell in CalendarModel.BuildMonth(_displayed.Year, _displayed.Month))
        {
            var date = cell.Date;
            var button = new Button
            {
                Content = date.Day.ToString(),
                Style = (Style)FindResource("DayButton"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };

            // Состояния задаём прямо в коде: DataTrigger'ы в ControlTemplate.Triggers
            // надёжно не срабатывали (привязка attached-свойства не резолвилась).
            if (date == _selected)
            {
                button.Background = accent;
                button.Foreground = Brushes.White;
                button.FontWeight = FontWeights.Bold;
            }
            else if (date == today)
            {
                button.Foreground = accent;
                button.FontWeight = FontWeights.Bold;
                button.BorderBrush = accent;
            }
            else if (!cell.IsCurrentMonth)
            {
                button.Foreground = dim;
            }

            button.Click += (_, _) => SelectDay(date);
            DaysGrid.Children.Add(button);
        }
    }

    private void UpdateFooter()
    {
        SelectedDateText.Text = Ru.LongDate(_selected);
    }

    private static string Capitalize(string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
}
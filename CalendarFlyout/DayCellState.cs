using System.Windows;

namespace CalendarFlyout;

/// <summary>Состояние ячейки дня — используется DataTrigger'ами в Styles.xaml.</summary>
public static class DayCellState
{
    public enum State
    {
        Normal,
        OtherMonth,
        Today,
        Selected,
    }

    public static readonly DependencyProperty StateProperty =
        DependencyProperty.RegisterAttached(
            "State",
            typeof(State),
            typeof(DayCellState),
            new PropertyMetadata(State.Normal));

    public static State GetState(DependencyObject obj) => (State)obj.GetValue(StateProperty);

    public static void SetState(DependencyObject obj, State value) => obj.SetValue(StateProperty, value);
}
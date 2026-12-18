using Avalonia;
using Avalonia.Controls;

namespace ShogiBoard.Views.Parts;

public partial class TimerViewer : UserControl
{
    public static readonly StyledProperty<string> TimerProperty =
        AvaloniaProperty.Register<TimerViewer, string>(nameof(Timer));

    public string Timer
    {
        get => GetValue(TimerProperty);
        set => SetValue(TimerProperty, value);
    }

    public TimerViewer()
    {
        InitializeComponent();
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Color = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace FreezeCoconut.Views.Controls;

/// <summary>
/// Linha reutilizável label + switch animado (bind TwoWay a IsOn). Substitui o
/// PictureBox + Paint handler imperativo do WinForms antigo.
/// </summary>
public partial class ToggleRow : UserControl
{
    public ToggleRow()
    {
        InitializeComponent();
        MouseLeftButtonUp += (_, _) => IsOn = !IsOn;
        MouseEnter += (_, _) => RowBg.Background = (Brush)FindResource("BgRowHover");
        MouseLeave += (_, _) => RowBg.Background = Brushes.Transparent;
        Loaded += (_, _) => UpdateVisual(false);
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(ToggleRow), new PropertyMetadata(""));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty IsOnProperty =
        DependencyProperty.Register(nameof(IsOn), typeof(bool), typeof(ToggleRow),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOnChanged));

    public bool IsOn
    {
        get => (bool)GetValue(IsOnProperty);
        set => SetValue(IsOnProperty, value);
    }

    private static void OnIsOnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ToggleRow)d).UpdateVisual(true);

    private void UpdateVisual(bool animate)
    {
        bool on = IsOn;
        var green = (Brush)FindResource("NeonGreen");
        var red = (Brush)FindResource("NeonRed");
        var trackOn = new SolidColorBrush(Color.FromRgb(0, 160, 100));
        var trackOff = (Brush)FindResource("BgRow");

        Track.Background = on ? trackOn : trackOff;
        Track.BorderBrush = on ? green : red;
        ValueText.Text = on ? "ON" : "OFF";
        ValueText.Foreground = on ? green : (Brush)FindResource("TextGray");

        double target = on ? 24 : 0;
        if (animate)
        {
            var anim = new DoubleAnimation(target, System.TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            KnobShift.BeginAnimation(TranslateTransform.XProperty, anim);
        }
        else
        {
            KnobShift.X = target;
        }
    }
}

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
        var accent = (Brush)FindResource("Accent");
        var glass = (Brush)FindResource("GlassFill");
        var stroke = (Brush)FindResource("GlassStroke");

        // Track: acento translúcido quando ON, glass neutro quando OFF
        Track.Background = on ? new SolidColorBrush(((SolidColorBrush)accent).Color) { Opacity = 0.22 } : glass;
        Track.BorderBrush = on ? accent : stroke;
        ValueText.Text = on ? "ON" : "OFF";
        ValueText.Foreground = on ? accent : (Brush)FindResource("TextDim");

        double target = on ? 22 : 0;
        var dur = System.TimeSpan.FromMilliseconds(160);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        if (animate)
        {
            KnobShift.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(target, dur) { EasingFunction = ease });
            KnobGlow.BeginAnimation(OpacityProperty,
                new DoubleAnimation(on ? 0.35 : 0.0, dur));
        }
        else
        {
            KnobShift.X = target;
            KnobGlow.Opacity = on ? 0.35 : 0.0;
        }
    }
}

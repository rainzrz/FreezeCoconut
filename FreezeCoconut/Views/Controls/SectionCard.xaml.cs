using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace FreezeCoconut.Views.Controls;

/// <summary>
/// Card colapsável com header (ícone + título + seta) e conteúdo. Substitui o
/// SectionInfo/ToggleSection construído à mão no WinForms.
/// </summary>
[ContentProperty(nameof(CardContent))]
public partial class SectionCard : UserControl
{
    public SectionCard()
    {
        InitializeComponent();
        Header.MouseLeftButtonUp += (_, _) => IsCollapsed = !IsCollapsed;
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SectionCard), new PropertyMetadata(""));
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(string), typeof(SectionCard), new PropertyMetadata(""));
    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    // Conteúdo do card (renomeado para não colidir com UserControl.Content)
    public static readonly DependencyProperty CardContentProperty =
        DependencyProperty.Register(nameof(CardContent), typeof(object), typeof(SectionCard), new PropertyMetadata(null));
    public object? CardContent { get => GetValue(CardContentProperty); set => SetValue(CardContentProperty, value); }

    public static readonly DependencyProperty IsCollapsedProperty =
        DependencyProperty.Register(nameof(IsCollapsed), typeof(bool), typeof(SectionCard),
            new PropertyMetadata(false, OnCollapsedChanged));
    public bool IsCollapsed { get => (bool)GetValue(IsCollapsedProperty); set => SetValue(IsCollapsedProperty, value); }

    private static void OnCollapsedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (SectionCard)d;
        bool collapsed = (bool)e.NewValue;
        card.Body.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        card.Arrow.Text = collapsed ? "▸" : "▾";
    }
}

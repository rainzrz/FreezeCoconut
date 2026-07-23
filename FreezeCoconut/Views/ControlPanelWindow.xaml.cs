using System.Windows;
using System.Windows.Input;
using FreezeCoconut.ViewModels;

namespace FreezeCoconut.Views;

public partial class ControlPanelWindow : Window
{
    public ControlPanelViewModel ViewModel { get; }

    public ControlPanelWindow(ControlPanelViewModel viewModel)
    {
        InitializeComponent();
        ViewModel = viewModel;
        DataContext = viewModel;

        // Drag pela title bar (substitui SendMessage/WM_NCLBUTTONDOWN)
        TitleBar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        };

        BtnMin.Click += (_, _) => WindowState = WindowState.Minimized;
        BtnClose.Click += (_, _) => Close();

        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }
}

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Lavka_Matie.Windows;

public partial class ConfirmWindow : Window
{
    public bool result { get; private set; }

    public ConfirmWindow()
    {
        InitializeComponent();
    }

    public void setMessage(string message)
    {
        messageText.Text = message;
    }

    private void yesOnClick(object? sender, RoutedEventArgs e)
    {
        result = true;
        Close();
    }

    private void noOnClick(object? sender, RoutedEventArgs e)
    {
        result = false;
        Close();
    }
}

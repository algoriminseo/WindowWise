using System.Windows;

namespace WindowWise.Views;

public partial class TrayCloseHintWindow : Window
{
    /// <summary>Loads the localized explanation for closing the window to the tray.</summary>
    public TrayCloseHintWindow() => InitializeComponent();

    /// <summary>Confirms that the main window should be hidden and the app should keep running.</summary>
    private void Hide_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}

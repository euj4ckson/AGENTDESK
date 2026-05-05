using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using PCHomeAgent.App.Services;

namespace PCHomeAgent.App;

public partial class MainWindow : Window
{
    private bool _allowClose;

    public MainWindow()
    {
        InitializeComponent();
        ApplyWindowIcon();
    }

    public void ShowFromTray()
    {
        ShowInTaskbar = true;

        if (!IsVisible)
        {
            Show();
        }

        WindowState = WindowState.Normal;
        Activate();
        Focus();
    }

    public void PrepareForExit()
    {
        _allowClose = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideToTray();
        }

        base.OnClosing(e);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            HideToTray();
        }

        base.OnStateChanged(e);
    }

    private void HideToTray()
    {
        ShowInTaskbar = false;
        Hide();
        WindowState = WindowState.Normal;
    }

    private void ApplyWindowIcon()
    {
        var iconPath = AppIconLocator.GetIconPath();

        if (!File.Exists(iconPath))
        {
            return;
        }

        Icon = BitmapFrame.Create(new Uri(iconPath));
    }
}

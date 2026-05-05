using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PCHomeAgent.App.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Action _openWindow;
    private readonly Action _exitApplication;
    private readonly Func<Task> _runStartupAppsAsync;
    private NotifyIcon? _notifyIcon;

    public TrayIconService(Action openWindow, Action exitApplication, Func<Task> runStartupAppsAsync)
    {
        _openWindow = openWindow;
        _exitApplication = exitApplication;
        _runStartupAppsAsync = runStartupAppsAsync;
    }

    public void Initialize()
    {
        if (_notifyIcon is not null)
        {
            return;
        }

        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir painel", null, (_, _) => _openWindow());
        menu.Items.Add("Executar apps de inicializacao", null, async (_, _) => await _runStartupAppsAsync());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => _exitApplication());

        _notifyIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "PC Home Agent",
            Visible = true,
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => _openWindow();
    }

    public void Dispose()
    {
        if (_notifyIcon is null)
        {
            return;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _notifyIcon = null;
    }

    private static Icon LoadTrayIcon()
    {
        var iconPath = AppIconLocator.GetIconPath();

        if (File.Exists(iconPath))
        {
            return new Icon(iconPath);
        }

        return SystemIcons.Application;
    }
}

using System.Threading;
using System.Windows;

namespace Labs626.UrPlug;

public partial class App : Application
{
    /// <summary>One copy: a second window would open a second connection to RoRoRo.</summary>
    private const string SingleInstanceName = @"Local\626labs.ur-plug.single-instance";

    private Mutex? _instance;
    private bool _owns;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instance = new Mutex(initiallyOwned: true, SingleInstanceName, out var isFirst);
        _owns = isFirst;

        if (!isFirst)
        {
            // Do NOT release: this process never owned it, and releasing a mutex you do not own throws.
            _instance.Dispose();
            _instance = null;
            Shutdown();
            return;
        }

        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        Theming.ThemeService.Start();
        var window = new UI.StoreWindow();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_owns) _instance?.ReleaseMutex();
        _instance?.Dispose();
        base.OnExit(e);
    }
}

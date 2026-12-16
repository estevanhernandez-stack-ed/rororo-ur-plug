using System.Net.Http;
using System.Threading;
using System.Windows;

namespace Labs626.UrPlug;

public partial class App : Application
{
    /// <summary>One copy: a second window would open a second connection to RoRoRo.</summary>
    private const string SingleInstanceName = @"Local\626labs.ur-plug.single-instance";

    private Mutex? _instance;
    private bool _owns;
    private Host.HostClient? _host;
    private HttpClient? _http;
    private IDisposable? _follow;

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

        _host = new Host.HostClient();
        _http = Net.UrPlugHttp.CreateClient(Net.UrPlugHttp.CreateHandler());
        var model = new UI.StoreViewModel(_host, _http, work => Dispatcher.InvokeAsync(work).Task.Unwrap(),
            opener: new UI.SystemLinkOpener());
        _follow = Theming.ThemeService.Follow(_host);

        var window = new UI.StoreWindow(model);
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _follow?.Dispose();
        _http?.Dispose();
        _host?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(2));
        if (_owns) _instance?.ReleaseMutex();
        _instance?.Dispose();
        base.OnExit(e);
    }
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Grpc.Core;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Host;
using Labs626.UrPlug.Net;
using Labs626.UrPlug.Theming;
using Labs626.UrPlug.Words;

namespace Labs626.UrPlug.UI;

/// <summary>
/// The storefront's state: the catalog cards, the status line and the one open install request.
/// Takes the host, the HTTP client and a dispatcher, so tests drive it with no window and no network.
/// </summary>
public sealed class StoreViewModel : INotifyPropertyChanged
{
    public const string LoadingLine = "Reading RoRoRo's catalog.";
    public const string NotConnectedLine = "Open Ur Plug from RoRoRo to install plugins.";
    public const string ConnectedSuffix = "Install asks RoRoRo first.";
    private const int DetailConcurrency = 4;

    private enum Phase { Loading, Loaded, Failed }

    private readonly IHostClient _host;
    private readonly HttpClient _http;
    private readonly Func<Func<Task>, Task> _ui;
    private readonly Func<byte[], ImageSource?> _decodeIcon;
    private readonly ILinkOpener? _opener;
    private readonly CancellationTokenSource _shutdown = new();

    private HostPalette _palette = HostPalette.Brand;
    private int _paletteVersion;
    private CancellationTokenSource? _load;
    private int _generation;
    private Phase _phase = Phase.Loading;
    private int _skipped;
    private string _failure = "";
    private bool _requestOpen;
    private string _statusLine = LoadingLine;

    /// <param name="ui">Runs work on the UI thread. Tests pass <c>f =&gt; f()</c>.</param>
    /// <param name="decodeIcon">PNG bytes to a frozen image, or null. Defaults to the real decoder.</param>
    /// <param name="opener">Opens a card's Source link. Null means no card shows one.</param>
    public StoreViewModel(IHostClient host, HttpClient http, Func<Func<Task>, Task> ui,
        Func<byte[], ImageSource?>? decodeIcon = null, ILinkOpener? opener = null)
    {
        _host = host;
        _http = http;
        _ui = ui;
        _decodeIcon = decodeIcon ?? IconDecoder.Decode;
        _opener = opener;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public ObservableCollection<CardViewModel> Cards { get; } = new();
    public AsyncRelayCommand RefreshCommand { get; }

    public string StatusLine
    {
        get => _statusLine;
        private set
        {
            if (_statusLine == value) return;
            _statusLine = value;
            Raise();
        }
    }

    /// <summary>The Try again button shows only when the catalog could not be read (R1.5).</summary>
    public bool ShowTryAgain => _phase == Phase.Failed;

    /// <summary>True while one install request is open (R4.2).</summary>
    public bool RequestOpen => _requestOpen;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Connects to RoRoRo and reads the catalog together, then loads each card's manifest and icon.</summary>
    public Task LoadAsync(CancellationToken ct) => ReloadAsync(connect: true, ct);

    /// <summary>Stops everything in flight. Called when the window closes; an open install request is cancelled too.</summary>
    public void Shutdown()
    {
        try { _shutdown.Cancel(); } catch (ObjectDisposedException) { }
    }

    private Task RefreshAsync()
        => ReloadAsync(connect: _host.State != HostState.Connected, CancellationToken.None);

    private async Task ReloadAsync(bool connect, CancellationToken ct)
    {
        CancellationTokenSource cts;
        int generation;
        try
        {
            var previous = _load;
            cts = CancellationTokenSource.CreateLinkedTokenSource(ct, _shutdown.Token);
            _load = cts;
            generation = ++_generation;
            previous?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        var token = cts.Token;
        try
        {
            await Ui(() =>
            {
                _phase = Phase.Loading;
                _skipped = 0;
                Cards.Clear();
                UpdateStatus();
            });

            var connectTask = connect ? ConnectQuietlyAsync(token) : Task.CompletedTask;
            var catalogTask = ReadCatalogAsync(token);
            await Task.WhenAll(connectTask, catalogTask);
            if (generation != _generation || token.IsCancellationRequested) return;

            var (read, failure) = catalogTask.Result;
            var cards = new List<CardViewModel>();
            await Ui(() =>
            {
                if (read is null)
                {
                    _phase = Phase.Failed;
                    _failure = failure;
                    _skipped = 0;
                }
                else
                {
                    _phase = Phase.Loaded;
                    _skipped = read.Skipped;
                    foreach (var entry in read.Entries)
                    {
                        var card = new CardViewModel(entry, InstallAsync, CanInstall, _opener);
                        cards.Add(card);
                        Cards.Add(card);
                    }
                }
                UpdateStatus();
                RaiseAllInstall();
            });

            using var slots = new SemaphoreSlim(DetailConcurrency);
            await Task.WhenAll(cards.Select(c => LoadDetailAsync(c, slots, token)));
        }
        catch (OperationCanceledException)
        {
            // A newer load or the window closing took over.
        }
        catch (Exception)
        {
            // Never throw out of a command: show it.
            if (generation == _generation)
            {
                await Ui(() =>
                {
                    _phase = Phase.Failed;
                    _failure = "Something went wrong.";
                    UpdateStatus();
                });
            }
        }
    }

    private async Task ConnectQuietlyAsync(CancellationToken ct)
    {
        try { await _host.ConnectAsync(ct); }
        catch { /* Failures already become host state; nothing here may stop the catalog. */ }
    }

    private async Task<(CatalogRead? Read, string Failure)> ReadCatalogAsync(CancellationToken ct)
    {
        try
        {
            return (await CatalogReader.FetchAsync(_http, ct), "");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (UrPlugReadException ex)
        {
            return (null, ex.Reason);
        }
        catch (Exception)
        {
            return (null, "Something went wrong.");
        }
    }

    private async Task LoadDetailAsync(CardViewModel card, SemaphoreSlim slots, CancellationToken ct)
    {
        await slots.WaitAsync(ct);
        try
        {
            await LoadManifestAsync(card, ct);
            await LoadIconAsync(card, ct);
        }
        finally
        {
            slots.Release();
        }
    }

    private async Task LoadManifestAsync(CardViewModel card, CancellationToken ct)
    {
        PluginManifest? manifest = null;
        try
        {
            manifest = await ManifestReader.FetchAsync(_http, card.Entry.InstallUrl, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // R2.3: say so on the card; Install stays available, the consent sheet shows the rest.
        }

        await Ui(() =>
        {
            if (manifest is null)
            {
                card.CapabilityState = CardViewModel.UnreadableText;
            }
            else if (!string.Equals(manifest.Id, card.Entry.Id, StringComparison.Ordinal))
            {
                card.CapabilityState = CardViewModel.IdMismatchText;
                card.IdMismatch = true;
            }
            else
            {
                foreach (var id in manifest.Capabilities) card.Capabilities.Add(CapabilityWords.Display(id));
                card.CapabilityState = card.Capabilities.Count == 0 ? CardViewModel.NoCapabilitiesText : "";
            }
        });
    }

    private async Task LoadIconAsync(CardViewModel card, CancellationToken ct)
    {
        ImageSource? image = null;
        try
        {
            var bytes = await IconProbe.FetchAsync(_http, card.Entry.InstallUrl, ct);
            if (bytes is not null) image = _decodeIcon(bytes);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // R3.2: no icon means the lettered tile.
        }

        if (image is null) return;

        var palette = _palette;
        var shown = await Task.Run(() => IconRecolor.Recolor(image, palette));
        await Ui(() =>
        {
            card.OriginalIcon = image;
            // A palette that arrived while this was working repaints the card itself.
            card.Icon = ReferenceEquals(palette, _palette) ? shown : IconRecolor.Recolor(image, _palette);
        });
    }

    /// <summary>
    /// Repaints every card's icon for a new palette. The recolour runs off the UI thread; a newer palette
    /// makes an older result drop. Call on the UI thread.
    /// </summary>
    public async Task ApplyPaletteAsync(HostPalette palette)
    {
        _palette = palette;
        var version = ++_paletteVersion;
        var cards = Cards.Where(c => c.OriginalIcon is not null).ToList();
        var shown = await Task.Run(() => cards.Select(c => IconRecolor.Recolor(c.OriginalIcon!, palette)).ToList());
        if (version != _paletteVersion) return;

        await Ui(() =>
        {
            for (var i = 0; i < cards.Count; i++) cards[i].Icon = shown[i];
        });
    }

    private bool CanInstall(CardViewModel card)
        => _host.State == HostState.Connected && !_requestOpen && !card.IdMismatch && !card.HasNeedsNewer;

    private async Task InstallAsync(CardViewModel card)
    {
        if (!CanInstall(card)) return;

        await Ui(() =>
        {
            _requestOpen = true;
            card.Outcome = "";
            card.OutcomeIsSuccess = false;
            Raise(nameof(RequestOpen));
            RaiseAllInstall();
        });

        string text;
        var success = false;
        var lostHost = false;
        try
        {
            var answer = await _host.RequestInstallAsync(card.Entry.InstallUrlText, _shutdown.Token);
            if (answer.RpcError is { } code)
            {
                text = OutcomeText.ForRpc(code);
                lostHost = code == StatusCode.Unavailable;
            }
            else
            {
                text = OutcomeText.For(answer.Outcome, answer.Detail);
                success = OutcomeText.IsSuccess(answer.Outcome);
            }
        }
        catch (OperationCanceledException)
        {
            text = OutcomeText.LostHost;
        }
        catch (Exception)
        {
            text = OutcomeText.LostHost;
        }

        await Ui(() =>
        {
            card.Outcome = text;
            card.OutcomeIsSuccess = success;
            _requestOpen = false;
            Raise(nameof(RequestOpen));
            if (lostHost || _host.State != HostState.Connected) UpdateStatus();
            RaiseAllInstall();
        });
    }

    private void RaiseAllInstall()
    {
        foreach (var card in Cards)
        {
            card.NeedsNewerLine = HostVersionGate.Line(card.Entry.MinHostVersion, _host.State == HostState.Connected ? _host.HostVersion : null);
            card.RaiseInstallChanged();
        }
    }

    /// <summary>
    /// The line under the title. The count and the host's state compose: "5 plugins. Install asks RoRoRo first."
    /// when connected, "5 plugins. Open Ur Plug from RoRoRo to install plugins." when not. UI thread only.
    /// </summary>
    private void UpdateStatus()
    {
        string line;
        switch (_phase)
        {
            case Phase.Loading:
                line = LoadingLine;
                break;
            case Phase.Failed:
                line = "Couldn't read RoRoRo's catalog: " + (_failure.EndsWith('.') ? _failure : _failure + ".");
                break;
            default:
                var count = Cards.Count;
                var tail = _host.State == HostState.Connected ? ConnectedSuffix : NotConnectedLine;
                line = $"{count} {(count == 1 ? "plugin" : "plugins")}. {tail}";
                if (_skipped > 0) line += $" {_skipped} {(_skipped == 1 ? "row" : "rows")} left out.";
                break;
        }

        StatusLine = line;
        Raise(nameof(ShowTryAgain));
    }

    private Task Ui(Action action) => _ui(() =>
    {
        action();
        return Task.CompletedTask;
    });

    private void Raise([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

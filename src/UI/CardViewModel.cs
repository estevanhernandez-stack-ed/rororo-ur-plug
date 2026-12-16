using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Labs626.UrPlug.Catalog;

namespace Labs626.UrPlug.UI;

/// <summary>One plugin card. Built from a catalog row; the manifest, icon and outcome arrive later.</summary>
public sealed class CardViewModel : INotifyPropertyChanged
{
    public const string ReadingText = "Reading what it asks for.";
    public const string UnreadableText = "Couldn't read what it asks for. RoRoRo's consent sheet will show it.";
    public const string IdMismatchText = "The plugin's manifest names a different id.";
    public const string NoCapabilitiesText = "It asks RoRoRo for nothing.";

    private ImageSource? _icon;
    private string _capabilityState = ReadingText;
    private string _outcome = "";
    private bool _outcomeIsSuccess;
    private bool _idMismatch;
    private string _needsNewerLine = "";

    public CardViewModel(CatalogEntry entry, Func<CardViewModel, Task> install, Func<CardViewModel, bool> canInstall,
        ILinkOpener? opener = null)
    {
        Entry = entry;
        Letter = LetterTile.LetterFor(entry.Name);
        InstallCommand = new AsyncRelayCommand(() => install(this), () => canInstall(this));
        _canInstall = canInstall;
        SourceUrl = GitHubRepoLink.RepoUrl(entry.InstallUrl);
        OpenSourceCommand = new RelayCommand(OpenSource, () => SourceUrl is not null && opener is not null);
        _opener = opener;
        Capabilities.CollectionChanged += (_, _) => Raise(nameof(HasCapabilities));
    }

    private readonly Func<CardViewModel, bool> _canInstall;
    private readonly ILinkOpener? _opener;

    public CatalogEntry Entry { get; }
    public string Id => Entry.Id;
    public string Name => Entry.Name;
    public string Publisher => Entry.Publisher;
    public string Description => Entry.Description;
    public string VersionText => string.IsNullOrWhiteSpace(Entry.LatestVersion) ? "" : "v" + Entry.LatestVersion;

    /// <summary>"publisher · version", with whichever part the catalog gave.</summary>
    public string Byline => string.Join(" \u00B7 ", new[] { Publisher, VersionText }.Where(s => !string.IsNullOrWhiteSpace(s)));

    public string Letter { get; }
    public string InstallAutomationName => "Install " + Entry.Name;

    public AsyncRelayCommand InstallCommand { get; }

    /// <summary>The plugin's repo page, derived from its install link. Null when the link is not a GitHub releases link.</summary>
    public Uri? SourceUrl { get; }

    public bool HasSource => SourceUrl is not null && _opener is not null;
    public string SourceAutomationName => "Source for " + Entry.Name;
    public RelayCommand OpenSourceCommand { get; }

    private void OpenSource()
    {
        if (SourceUrl is { } url) _opener?.Open(url);
    }

    /// <summary>What the plugin's manifest asks for, in RoRoRo's consent-sheet wording.</summary>
    public ObservableCollection<string> Capabilities { get; } = new();

    public bool HasCapabilities => Capabilities.Count > 0;

    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            if (Set(ref _icon, value))
            {
                Raise(nameof(HasIcon));
                Raise(nameof(ShowLetterTile));
            }
        }
    }

    /// <summary>The icon as the plugin published it. <see cref="Icon"/> is this, repainted for the current palette.</summary>
    public ImageSource? OriginalIcon { get; set; }

    public bool HasIcon => _icon is not null;
    public bool ShowLetterTile => _icon is null;

    public string CapabilityState
    {
        get => _capabilityState;
        set
        {
            if (Set(ref _capabilityState, value)) Raise(nameof(HasCapabilityState));
        }
    }

    public bool HasCapabilityState => !string.IsNullOrEmpty(_capabilityState);

    /// <summary>Empty until a click (R4.4): nothing about installed state is shown before one.</summary>
    public string Outcome
    {
        get => _outcome;
        set
        {
            if (Set(ref _outcome, value)) Raise(nameof(HasOutcome));
        }
    }

    public bool HasOutcome => !string.IsNullOrEmpty(_outcome);

    public bool OutcomeIsSuccess
    {
        get => _outcomeIsSuccess;
        set => Set(ref _outcomeIsSuccess, value);
    }

    /// <summary>The manifest named a different id than the catalog row (R2.4). Install stays off.</summary>
    public bool IdMismatch
    {
        get => _idMismatch;
        set
        {
            if (Set(ref _idMismatch, value)) InstallCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Set when the plugin needs a newer RoRoRo than the connected one. Empty means no gate. Install stays off.</summary>
    public string NeedsNewerLine
    {
        get => _needsNewerLine;
        set
        {
            if (!Set(ref _needsNewerLine, value)) return;
            Raise(nameof(HasNeedsNewer));
            InstallCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasNeedsNewer => !string.IsNullOrEmpty(_needsNewerLine);

    /// <summary>Whether the Install button is on right now. Tests read this.</summary>
    public bool CanInstall => _canInstall(this);

    public void RaiseInstallChanged() => InstallCommand.RaiseCanExecuteChanged();

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }

    private void Raise(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

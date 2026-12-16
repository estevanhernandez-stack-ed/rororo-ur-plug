using System.Windows;

namespace Labs626.UrPlug.UI;

public partial class StoreWindow : Window
{
    private readonly StoreViewModel _model;

    private bool _scrollQueued;

    private void ScrollToTopSoon()
    {
        if (_scrollQueued) return;
        _scrollQueued = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () =>
        {
            _scrollQueued = false;
            CardScroll.ScrollToTop();
        });
    }

    public StoreWindow(StoreViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        Theming.ThemeService.Attach(this);
        // Defensive: keep the list at the top. Take focus off the cards, and scroll to the top each time
        // a fresh card list arrives (first load and Refresh).
        model.Cards.CollectionChanged += (_, _) => ScrollToTopSoon();
        Loaded += async (_, _) =>
        {
            Focus();
            await model.LoadAsync(CancellationToken.None);
        };
        Closing += (_, _) => _model.Shutdown();
    }
}

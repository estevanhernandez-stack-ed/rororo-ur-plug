using System.Windows;

namespace Labs626.UrPlug.UI;

public partial class StoreWindow : Window
{
    private readonly StoreViewModel _model;

    public StoreWindow(StoreViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        Theming.ThemeService.Attach(this);
        Loaded += async (_, _) => await model.LoadAsync(CancellationToken.None);
        Closing += (_, _) => _model.Shutdown();
    }
}

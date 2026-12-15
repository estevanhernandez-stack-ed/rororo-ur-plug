using System.Windows;

namespace Labs626.UrPlug.UI;

public partial class StoreWindow : Window
{
    public StoreWindow()
    {
        InitializeComponent();
        Theming.ThemeService.Attach(this);
    }
}

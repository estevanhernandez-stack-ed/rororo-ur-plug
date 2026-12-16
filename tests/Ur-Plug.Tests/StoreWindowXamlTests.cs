using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.UI;

namespace Labs626.UrPlug.Tests;

/// <summary>
/// The XAML compiles, but a bad binding or a bad resource only shows when it loads. These load the window
/// and the button style on an STA thread, with no Application and no EXE, and lay the cards out.
/// </summary>
public class StoreWindowXamlTests
{
    private static void OnSta(Action work)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { work(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "The STA work did not finish.");
        if (failure is not null) throw new Exception("STA work failed: " + failure.Message, failure);
    }

    private static CatalogEntry Entry(string id, string name) =>
        new(id, name, "About " + name + ".", "626Labs LLC", "1.0.0", new Uri("https://example.test/" + id + "/"),
            "https://example.test/" + id + "/", null);

    [Fact]
    public void The_window_loads_and_lays_out_a_card_for_each_catalog_row()
    {
        OnSta(() =>
        {
            var model = new StoreViewModel(new FakeHost(), new HttpClient(), f => f(), _ => null);
            var window = new StoreWindow(model);
            var card = new CardViewModel(Entry("a.one", "RoRoRo Ur One"), _ => Task.CompletedTask, _ => true);
            card.Capabilities.Add("Ask RoRoRo to install other plugins.");
            model.Cards.Add(card);
            model.Cards.Add(new CardViewModel(Entry("b.two", "RoRoRo Ur Two"), _ => Task.CompletedTask, _ => false));

            // A window that was never shown has no visual tree of its own; lay out its content instead.
            var content = (FrameworkElement)window.Content;
            content.Measure(new Size(900, 640));
            content.Arrange(new Rect(0, 0, 900, 640));
            content.UpdateLayout();

            var buttons = new List<Button>();
            Collect(content, buttons);
            Assert.Contains(buttons, b => (string?)b.GetValue(System.Windows.Automation.AutomationProperties.NameProperty) == "Install RoRoRo Ur One");
            Assert.Contains(buttons, b => (string?)b.GetValue(System.Windows.Automation.AutomationProperties.NameProperty) == "Install RoRoRo Ur Two");
        });
    }

    [Fact]
    public void The_styles_in_App_xaml_parse_with_a_button_and_a_scrollbar_style()
    {
        var path = Path.Combine(RepoRoot(), "src", "App.xaml");
        var text = File.ReadAllText(path);
        var start = text.IndexOf("<Style ", StringComparison.Ordinal);
        var end = text.LastIndexOf("</Style>", StringComparison.Ordinal) + "</Style>".Length;
        Assert.True(start > 0 && end > start, "Could not find the styles in App.xaml.");
        var xaml = "<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
                 + "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + text[start..end] + "</ResourceDictionary>";

        OnSta(() =>
        {
            var dictionary = (ResourceDictionary)XamlReader.Parse(xaml);
            var styles = dictionary.Values.OfType<Style>().ToList();
            Assert.Contains(styles, s => s.TargetType == typeof(Button));
            var scroll = Assert.Single(styles, s => s.TargetType == typeof(ScrollBar));
            Assert.Contains(scroll.Setters.OfType<Setter>(), s => s.Property == FrameworkElement.WidthProperty && (double)s.Value == 10);
            // The implicit style carries a template, so it replaces the light Windows look.
            Assert.Contains(scroll.Setters.OfType<Setter>(), s => s.Property == Control.TemplateProperty);
        });
    }

    private static void Collect(DependencyObject root, List<Button> into)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Button b) into.Add(b);
            Collect(child, into);
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Ur-Plug.csproj"))) dir = dir.Parent;
        Assert.False(dir is null, "Could not locate Ur-Plug.csproj above the test assembly.");
        return dir!.FullName;
    }
}

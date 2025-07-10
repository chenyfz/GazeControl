using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using Serilog;

namespace GazeControl.Windows;

public class WikiLink
{
    public string Name { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
}

public partial class WikiGameWindow : Window
{
    private readonly List<WikiLink> _wikiLinks = new()
    {
        new WikiLink { Name = "Apple Inc.", Link = "https://en.wikipedia.org/wiki/Apple_Inc." },
        new WikiLink { Name = "Steve Jobs", Link = "https://en.wikipedia.org/wiki/Steve_Jobs" },
        new WikiLink { Name = "iPhone", Link = "https://en.wikipedia.org/wiki/IPhone" },
        new WikiLink { Name = "iPad", Link = "https://en.wikipedia.org/wiki/IPad" },
        new WikiLink { Name = "MacBook", Link = "https://en.wikipedia.org/wiki/MacBook" },
        new WikiLink { Name = "iOS", Link = "https://en.wikipedia.org/wiki/IOS" },
        new WikiLink { Name = "macOS", Link = "https://en.wikipedia.org/wiki/MacOS" },
        new WikiLink { Name = "App Store", Link = "https://en.wikipedia.org/wiki/App_Store_(iOS/iPadOS)" },
        new WikiLink { Name = "iTunes", Link = "https://en.wikipedia.org/wiki/ITunes" },
        new WikiLink { Name = "Apple Watch", Link = "https://en.wikipedia.org/wiki/Apple_Watch" },
        new WikiLink { Name = "Tim Cook", Link = "https://en.wikipedia.org/wiki/Tim_Cook" },
        new WikiLink { Name = "Silicon Valley", Link = "https://en.wikipedia.org/wiki/Silicon_Valley" },
        new WikiLink { Name = "Cupertino", Link = "https://en.wikipedia.org/wiki/Cupertino,_California" },
        new WikiLink { Name = "Technology", Link = "https://en.wikipedia.org/wiki/Technology" },
        new WikiLink { Name = "Computer", Link = "https://en.wikipedia.org/wiki/Computer" }
    };

    public WikiGameWindow()
    {
        InitializeComponent();
        LoadWikiLinks();
    }

    private void LoadWikiLinks()
    {
        LinkItemsControl.ItemsSource = _wikiLinks;
    }

    private void OnLinkClicked(object sender, MouseButtonEventArgs e)
    {
        if (sender is not System.Windows.Controls.TextBlock textBlock) return;
        if (textBlock.Tag is not string link) return;

        try
        {
            Log.Information("WikiGame link clicked: {LinkName} -> {Link}", textBlock.Text, link);
            Process.Start(new ProcessStartInfo { FileName = link, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open wiki link: {Link}", link);
            MessageBox.Show($"Failed to open link: {link}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }
} 
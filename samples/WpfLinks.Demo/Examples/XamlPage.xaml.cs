// SPDX-License-Identifier: MPL-2.0
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using WpfLinks.Check;

namespace WpfLinks.Demo;

public partial class XamlPage : UserControl
{
    internal IReadOnlyList<Finding> Findings { get; private set; } = [];

    private const string Header = """
        <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks"
            xmlns:ex="clr-namespace:WpfLinks.Experimental;assembly=WpfLinks">
        """;
    private const string Broken = Header + "\n" + """
          <Grid>
            <wl:Links.Connections>
              <ex:ConnectionList>
                <ex:ConnectExtension Source="Mic" SourcePort="out"
                                     Target="Desk" TargetPort="in" />
              </ex:ConnectionList>
            </wl:Links.Connections>
            <Button wl:Links.Id="Mic">
              <wl:Links.Ports><wl:PortCollection>
                <wl:Port Id="out" DataType="audio" />
              </wl:PortCollection></wl:Links.Ports>
            </Button>
            <Button wl:Links.Id="Desk">
              <wl:Links.Ports><wl:PortCollection>
                <wl:Port Id="in" DataType="video" />
              </wl:PortCollection></wl:Links.Ports>
            </Button>
            <Button wl:Links.Id="Deck" />
            <Button wl:Links.Id="Deck" />
          </Grid>
          <Button wl:Links.Id="Aux" />
        </StackPanel>
        """;
    private const string BindingExample = Header + "\n" + """
          <Grid wl:Links.Connections="{Binding Left}">
            <Button wl:Links.Id="Same" />
            <Button wl:Links.Id="{Binding Key}" />
            <Button wl:Links.Id="{Binding Key}" />
            <Grid wl:Links.Connections="{Binding Nested}">
              <Button wl:Links.Id="Same" />
            </Grid>
          </Grid>
          <Grid wl:Links.Connections="{Binding Right}">
            <Button wl:Links.Id="Same" />
          </Grid>
          <ItemsControl ItemsSource="{Binding Items}">
            <ItemsControl.ItemTemplate>
              <DataTemplate>
                <Button wl:Links.Id="Same" />
              </DataTemplate>
            </ItemsControl.ItemTemplate>
          </ItemsControl>
        </StackPanel>
        """;

    public XamlPage()
    {
        InitializeComponent();
        LoadExample(Broken);
    }

    private void Errors(object sender, RoutedEventArgs e) => LoadExample(Broken);
    private void Fixed(object sender, RoutedEventArgs e) => LoadExample(Broken.ReplaceLineEndings("\n")
        .Replace("video", "audio")
        .Replace("<Button wl:Links.Id=\"Deck\" />\n  </Grid>", "<Button wl:Links.Id=\"Backup\" />\n  </Grid>")
        .Replace("  <Button wl:Links.Id=\"Aux\" />", ""));
    private void Dynamic(object sender, RoutedEventArgs e) => LoadExample(BindingExample);

    private void LoadExample(string text)
    {
        SourceText.Text = text;
        SourceText.ScrollToHome();
        Analyze();
    }

    private void Run(object sender, RoutedEventArgs e) => Analyze();

    private void ClearResults(object sender, TextChangedEventArgs e)
    {
        Findings = [];
        Issues.Items.Clear();
        Status.Text = "Source changed. Choose Analyze to refresh.";
    }

    private void Analyze()
    {
        Issues.Items.Clear();
        try
        {
            using var source = new StringReader(SourceText.Text);
            Findings = XamlInspector.Inspect(source);
            Status.Text = Findings.Count == 0 ? "No static findings" : $"Static findings   ·   {Findings.Count}";
            foreach (var item in Findings)
                Issues.Items.Add($"{item.Code}   ·   Line {item.Line}   ·   {item.Message}");
        }
        catch (XmlException ex)
        {
            Findings = [];
            Status.Text = $"Cannot read XML at line {ex.LineNumber}, column {ex.LinePosition}";
            Issues.Items.Add(ex.Message);
        }
    }

    private void Locate(object sender, SelectionChangedEventArgs e)
    {
        int i = Issues.SelectedIndex;
        if (i < 0 || i >= Findings.Count)
            return;
        int line = Findings[i].Line - 1;
        if (line >= 0 && line < SourceText.LineCount)
        {
            SourceText.IsInactiveSelectionHighlightEnabled = true;
            SourceText.ScrollToLine(line);
            SourceText.Select(SourceText.GetCharacterIndexFromLineIndex(line), SourceText.GetLineLength(line));
        }
    }
}

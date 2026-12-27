// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WpfLinks.Demo;

public partial class PatchPage : UserControl
{
    private sealed record Channel(string Title, string Detail, Brush Color, Brush Tint, Geometry Icon);

    private readonly ObservableCollection<Link> routes = [];
    private readonly Dictionary<string, LinkAppearance> styles = [];
    private readonly List<ContentControl> sources = [];
    private const string In = "in", Out = "out";

    public PatchPage()
    {
        InitializeComponent();
        Add(Inputs, "voice", "Microphone", "Input 01   /   Mono", "#65E4CF",
            "M8,6 A4,4 0 0 1 16,6 V11 A4,4 0 0 1 8,11 Z M5,11 A7,7 0 0 0 19,11 M12,18 V22 M9,22 H15");
        Add(Inputs, "keys", "Synthesizer", "Input 02   /   Stereo", "#B59BFF",
            "M2,5 H22 V19 H2 Z M7,5 V19 M12,5 V19 M17,5 V19 M6,5 V12 H8 V5 M16,5 V12 H18 V5");
        Add(Inputs, "beat", "Drum loop", "Input 03   /   Stereo", "#FFAF67",
            "M2,10 V14 M6,6 V18 M10,2 V22 M14,7 V17 M18,4 V20 M22,10 V14");
        Add(Outputs, "studio", "Studio monitors", "Output A   /   Stereo", "#B59BFF",
            "M5,2 H19 V22 H5 Z M9,15 A3,3 0 1 1 15,15 A3,3 0 1 1 9,15 M11,7 H13");
        Add(Outputs, "phones", "Headphones", "Output B   /   Stereo", "#FFAF67",
            "M3,13 V11 A9,9 0 0 1 21,11 V13 M3,13 H7 V21 H5 Q3,21 3,18 Z M21,13 H17 V21 H19 Q21,21 21,18 Z");
        Add(Outputs, "record", "Recorder", "Output C   /   Stereo", "#65E4CF",
            "M2,12 A10,10 0 1 1 22,12 A10,10 0 1 1 2,12 M8,12 A4,4 0 1 1 16,12 A4,4 0 1 1 8,12");
        Add(null, "mix", "Input group", "3 channels", "#78C4FF",
            "M2,7 L12,2 22,7 12,12 Z M2,12 L12,17 22,12 M2,17 L12,22 22,17");
        Links.SetParents(Host, [new("voice", "mix", Out), new("keys", "mix", Out), new("beat", "mix", Out)]);
        Links.SetPortRules(Host, (_, port) => new PortRule(port == Out ? PortDirection.Output : PortDirection.Input));
        Links.SetStyleResolver(Host, link => styles.GetValueOrDefault(link.Source));
        Links.SetConnections(Host, routes);
        routes.CollectionChanged += (_, _) => Count.Text = routes.Count == 1 ? "1 link" : $"{routes.Count} links";
        Reset(this, new RoutedEventArgs());
    }

    private void Add(StackPanel? column, string id, string name, string detail, string hex, string icon)
    {
        var ink = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(ink);
        brush.Freeze();
        bool output = column == Outputs;
        if (!output)
            styles.Add(id, new LinkAppearance { Stroke = brush });
        var item = column == null ? Group : new ContentControl { Margin = new Thickness(0, 0, 0, 19) };
        item.ContentTemplate = (DataTemplate)Resources["Channel"];
        Links.SetId(item, id);
        Links.SetPorts(item, [new Port { Id = output ? In : Out,
            Side = output ? Dock.Left : Dock.Right, Fill = brush, Radius = 6.5 }]);
        item.Content = new Channel(name, detail, brush, new SolidColorBrush(ink with { A = 32 }), Geometry.Parse(icon));
        column?.Children.Add(item);
        if (column == Inputs)
        {
            item.RenderTransform = new TranslateTransform();
            sources.Add(item);
        }
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        BeginAnimation(ProgressProperty, null);
        SetValue(ProgressProperty, 0d);
        SetProgress(0);
        Links.CancelEdit(Host);
        SetFolded(false);
        Choose(Curve, e);
        routes.Clear();
        routes.Add(new Link("voice", "record").WithPorts(Out, In));
        routes.Add(new Link("keys", "studio").WithPorts(Out, In));
    }

    private void Choose(object sender, RoutedEventArgs e)
    {
        Links.SetShape(Host, sender == Curve ? LinkShape.Bezier : sender == Wave ? LinkShape.Wave : LinkShape.RoundedStep);
        foreach (var button in new[] { Curve, Steps, Wave })
        {
            button.Background = sender == button ? new SolidColorBrush(Color.FromRgb(45, 63, 87)) : Brushes.Transparent;
            button.Foreground = sender == button ? Brushes.White : Brushes.LightSteelBlue;
        }
    }

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(PatchPage),
        new PropertyMetadata(0d, (page, args) => ((PatchPage)page).SetProgress((double)args.NewValue)));

    private void Collapse(object sender, RoutedEventArgs e)
    {
        double from = (double)GetValue(ProgressProperty);
        double to = Fold.Content as string == "Group inputs" ? 1 : 0;
        BeginAnimation(ProgressProperty, null);
        SetValue(ProgressProperty, to);
        if (SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast)
        {
            BeginAnimation(ProgressProperty, new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(310))
            {
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            });
        }
        Fold.Content = to == 1 ? "Show inputs" : "Group inputs";
    }

    private void SetProgress(double fraction)
    {
        bool folded = fraction >= 1;
        if (folded != (Group.Visibility == Visibility.Visible))
            SetFolded(folded);
        for (int j = 0; j < sources.Count; j++)
        {
            var source = sources[j];
            ((TranslateTransform)source.RenderTransform).Y = fraction * (1 - j) * 92;
            source.Opacity = 1 - fraction * .7;
        }
    }

    private void SetFolded(bool folded)
    {
        Group.Visibility = folded ? Visibility.Visible : Visibility.Collapsed;
        Inputs.Visibility = folded ? Visibility.Collapsed : Visibility.Visible;
        Links.SetIsExpanded(Group, !folded);
        Fold.Content = folded ? "Show inputs" : "Group inputs";
    }
}

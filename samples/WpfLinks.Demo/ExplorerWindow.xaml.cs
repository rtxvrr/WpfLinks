// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class ExplorerWindow : Window, IVirtualLinkLayout
{
    public ObservableCollection<Link> Connections { get; } =
    [
        new("Studio camera", "Preview") { SourcePort = "Video", TargetPort = "In" },
        new("Studio camera", "Mix bus") { SourcePort = "Audio", TargetPort = "In" },
        new("Desk mic", "Mix bus") { SourcePort = "Out", TargetPort = "In" },
        new("Field recorder", "Archive") { SourcePort = "Out", TargetPort = "In" }
    ];

    public ObservableCollection<LinkParent> Parents { get; } = [];

    public IReadOnlyList<Gesture> Gestures { get; } =
    [
        new("Drag", ModifierKeys.None, Key.None),
        new("Shift + drag", ModifierKeys.Shift, Key.None),
        new("Ctrl + K + drag", ModifierKeys.Control, Key.K)
    ];

    public IReadOnlyList<Group> Sources { get; } =
    [
        new("Capture", false,
            new Group("Studio A", false, new Camera("Studio camera"), new Feed("Desk mic", "\uE720")),
            new Group("Field kit", false, new Feed("Field recorder", "\uE8D6"),
                new Feed("Handheld mic", "\uE720"))),
        new("Playback", false, new Feed("Title sequence", "\uE714"),
            new Feed("Theme music", "\uE8D6"), new Feed("Guest interview", "\uE714"))
    ];

    public IReadOnlyList<Group> Destinations { get; } =
    [
        new("Control room", true, new Output("Preview", "\uE7F4"), new Output("Mix bus", "\uE995")),
        new("Delivery", true, new Output("Archive", "\uE8B7"), new Output("Live stream", "\uE774"),
            new Output("Press feed", "\uE8A7")),
        new("Monitoring", true, new Output("Green room", "\uE7F4"), new Output("Headphones", "\uE7F6"),
            new Output("Studio monitors", "\uE767"))
    ];

    private readonly Dictionary<string, Group> parentById = [];
    private readonly HashSet<string> inputs = [];
    private readonly HashSet<string> outputs = [];

    public ExplorerWindow(bool stress = false)
    {
        if (stress)
        {
            Sources = StressData.Build(false);
            Destinations = StressData.Build(true);
            Connections = new(StressData.Generate(Sources, Destinations, seed, false));
        }
        foreach (var group in Sources)
            Register(group, inputs);
        foreach (var group in Destinations)
            Register(group, outputs);

        InitializeComponent();
        if (stress)
            EnableStressMode();
        History = new EditHistory(Connections, SelectLink);
        DataContext = this;
        ConfigureEdits();
        ConfigureSearch();
        ConfigureKeys();
        ConfigureStyles();
        DemoPalette.ApplyTo(this, ContrastToggle, ReduceMotion, Surface);
        ReduceMotion.Checked += (_, _) => StopScrolling();
        RoutePicker.SelectionChanged += (_, _) => QueueBundleUpdate();
        BundleToggle.Checked += (_, _) => QueueBundleUpdate();
        BundleToggle.Unchecked += (_, _) => QueueBundleUpdate();
        Connections.CollectionChanged += (_, _) => QueueBundleUpdate();
        Closed += (_, _) => StopScrolling();
    }

    public Predicate<Link> ConnectionFilter => link =>
        inputs.Contains(link.Source) && outputs.Contains(link.Target) ||
        DirectionPicker.SelectedIndex == 1 && outputs.Contains(link.Source) && inputs.Contains(link.Target);

    private void Register(Group group, HashSet<string> endpoints)
    {
        endpoints.Add(group.Id);
        groups.Add(group.Id, group);
        group.PropertyChanged += GroupChanged;
        foreach (var child in group.Children)
        {
            Parents.Add(new LinkParent(child.Id, group.Id, "Group"));
            parentById.Add(child.Id, group);
            if (child is Group nested)
                Register(nested, endpoints);
            else
                endpoints.Add(child.Id);
        }
    }

    private void Show_Click(object sender, RoutedEventArgs e)
    {
        if (RoutePicker.SelectedItem is not Link link)
            return;

        StopScrolling();
        Reveal(link.Source);
        Reveal(link.Target);
        Dispatcher.InvokeAsync(() =>
        {
            bool forward = inputs.Contains(link.Source);
            var input = forward ? link.Source : link.Target;
            var output = forward ? link.Target : link.Source;
            if (left != null && right != null)
            {
                left.Show(input);
                right.Show(output);
                return;
            }
            BringIntoView(SourceList, input);
            BringIntoView(DestinationList, output);
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private GalleryWindow? examples;

    private void Examples_Click(object sender, RoutedEventArgs e)
    {
        if (examples != null)
        {
            if (examples.WindowState == WindowState.Minimized)
                examples.WindowState = WindowState.Normal;
            examples.Activate();
            return;
        }
        examples = new GalleryWindow { Owner = this };
        examples.Closed += (_, _) => examples = null;
        examples.Show();
    }

    private void Reveal(string id)
    {
        while (parentById.TryGetValue(id, out var group))
        {
            group.IsExpanded = true;
            id = group.Id;
        }
    }

    private static void BringIntoView(FrameworkElement list, string id)
    {
        foreach (var child in Descendants(list))
        {
            if (Links.GetId(child) == id)
            {
                child.BringIntoView();
                return;
            }
        }
    }

    internal static IEnumerable<FrameworkElement> Descendants(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is FrameworkElement element)
                yield return element;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e) => Links.DeleteSelected(Surface);
}

public sealed record Gesture(string Name, ModifierKeys Modifiers, Key ActivationKey);

public abstract class Entry(string id)
{
    public string Id { get; } = id;
}

public sealed class Group(string id, bool isDestination, params Entry[] children) : Entry(id), INotifyPropertyChanged
{
    private bool isExpanded = true;
    public bool IsFlat { get; init; }

    public bool IsDestination { get; } = isDestination;
    public IReadOnlyList<Entry> Children { get; } = children;
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsExpanded
    {
        get => isExpanded;
        set
        {
            if (isExpanded == value)
                return;
            isExpanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }
}

public abstract class Endpoint(string id, string icon) : Entry(id)
{
    public string Icon { get; } = icon;
}

public sealed class Camera(string id) : Endpoint(id, "\uE714");
public sealed class Feed(string id, string icon) : Endpoint(id, icon);
public sealed class Output(string id, string icon) : Endpoint(id, icon);

// SPDX-License-Identifier: MPL-2.0
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using WpfLinks;

public sealed class Model
{
    public Model() { Connections = new ObservableCollection<Link>(); }
    public ObservableCollection<Link> Connections { get; private set; }
    public Link Selected { get; set; }
}

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
            var app = new Application();
#if NET35
            Grid view;
            using (var stream = typeof(Program).Assembly.GetManifestResourceStream("PackageConsumer.View.xaml"))
                view = (Grid)System.Windows.Markup.XamlReader.Load(stream);
#else
            var view = (Grid)Application.LoadComponent(new Uri("/PackageConsumer;component/View.xaml", UriKind.Relative));
#endif
            var model = new Model();
            var link = new Link("source", "target").WithPorts("out", "in");
            model.Connections.Add(link);
            model.Selected = link;
            view.DataContext = model;
            var window = new Window
            {
                Content = view, Width = 400, Height = 200, WindowStyle = WindowStyle.None,
                ShowActivated = false, ShowInTaskbar = false, Left = -10000, Top = -10000, Opacity = 0
            };
            window.Show();
            Drain();
            Require(Links.GetPorts(view.Children[0]).Count == 1 && Links.GetAllowElementDrag(view) &&
                Links.GetShowOffscreenLinks(view) && Links.GetBundleGroupLinks(view), "XAML properties");
            Require(ReferenceEquals(Links.GetSelectedLink(view), link), "Initial selection");
            Require(Links.GetBundleMembers(view, link).Count == 1, "Projected connection");
            Require(ReferenceEquals(Links.HitTest(view, new Point(160, 70)), link), "Bézier hit");
            var styled = link.WithStyle(System.Windows.Media.Colors.Red, 3, LinkShape.Wave);
            Require(styled.SourcePort == "out" && styled.Thickness == 3 && link.Thickness == null, "Style copy");
            Require(link.Equals(link.WithPorts("out", "in")) && !link.Equals(styled), "Record equality");
            Links.SetShape(view, LinkShape.RoundedStep);
            Drain();
            Require(ReferenceEquals(Links.HitTest(view, new Point(160, 70 + 140 * .42 * .4)), link), "Rounded step hit");
            Require(Links.DeleteSelected(view), "Delete");
            Drain();
            Require(model.Connections.Count == 0 && model.Selected == null &&
                Links.GetSelectedLink(view) == null &&
                BindingOperations.IsDataBound(view, Links.SelectedLinkProperty), "Two-way binding after deletion");
            model.Connections.Add(styled);
            model.Selected = styled;
            view.GetBindingExpression(Links.SelectedLinkProperty).UpdateTarget();
            Drain();
            Require(ReferenceEquals(Links.GetSelectedLink(view), styled), "Reselect after deletion");
            model.Connections.Clear();
            Drain();
            Require(model.Selected == null && Links.GetSelectedLink(view) == null, "Selection after collection reset");
            Require(Links.GetTwoStep(view) && Links.GetAllowReconnect(view) && Links.GetHighlightTargets(view) &&
                Links.GetAutoScroll(view) && Links.GetExpandOnHover(view) &&
                Links.GetHoverDelay(view) == TimeSpan.FromMilliseconds(400), "Gesture properties");
            Links.SetUniqueness(view, LinkUniqueness.Directed);
            var original = link.WithId("first");
            var reverse = new Link("target", "source").WithPorts("in", "out").WithId("second");
            Require(Links.Create(view, original).IsAllowed && Links.Create(view, reverse).IsAllowed,
                "Opposite directions");
            Require(!Links.Create(view, link).IsAllowed && Links.GetLastResult(view).Code == "duplicate",
                "Repeated direction");
            var replacement = styled.WithId("first");
            Require(Links.Reconnect(view, original, replacement).IsAllowed, "Replace by identity");
            Drain();
            Require(ReferenceEquals(Links.GetSelectedLink(view), replacement) &&
                ReferenceEquals(model.Connections[0], replacement) && Links.DeleteSelected(view) &&
                ReferenceEquals(model.Connections[0], reverse), "Delete replacement only");
            model.Connections.Clear();
            Drain();
            Require(Links.ChooseEndpoint(view, "source", "out"), "Choose a source");
            Links.Synchronize(view);
            Require(Links.GetPendingSource(view) == "source" && !view.IsMouseCaptured, "Pending source ID");
            Require(Links.ChooseEndpoint(view, "target", "in") && model.Connections.Count == 1 &&
                link.Equals(model.Connections[0]) && Links.GetPendingSource(view) == null, "Two-click creation");
            Require(Links.GetPath(view, model.Connections[0]).IsFrozen, "Read-only path geometry");
            Links.SetHighContrast(view, true);
            Links.SetFocusFilter(view, item => item.Source == "source");
            Links.SetPreviewLink(view, model.Connections[0]);
            Links.SetShape(view, LinkShape.Straight);
            Links.Synchronize(view);
            var choices = Links.InspectAt(view, new Point(160, 70));
            Require(choices.Count == 1 && ReferenceEquals(choices[0].Link, model.Connections[0]) &&
                !choices[0].RemoteSource.HasValue, "Inspect a highlighted link");
            Links.SetPreviewLink(view, null);
            Links.SetHighContrast(view, null);
            Links.SetFocusFilter(view, null);
            Require(Links.IsEndpointVisible(view, "source") && Links.GetKeyboardChoices(view).Count == 2 &&
                Links.BeginKeyboardEdit(view, new LinkAddress("source", "out")) &&
                Links.IsKeyboardEditing(view), "Keyboard source");
            Links.CancelEdit(view);
            Require(!Links.IsKeyboardEditing(view), "Cancel keyboard edit");
            var appearance = new LinkAppearance
            {
                EndMarker = LinkMarker.Arrow, StartMarker = LinkMarker.Diamond, Label = "Patched",
                LabelPosition = .5, Stroke = System.Windows.Media.Brushes.ForestGreen
            };
            Links.SetStyleResolver(view, item => appearance);
            Links.Synchronize(view);
            var label = Links.GetLabel(view, model.Connections[0]);
            Require(label.HasValue && label.Value.Text == "Patched" &&
                label.Value.Bounds.Contains(new Point(160, 70)), "Label placement");
            appearance.Label = null;
            Links.InvalidateStyle(view, model.Connections[0]);
            Require(!Links.GetLabel(view, model.Connections[0]).HasValue, "Style refresh");
            var operation = new LinkApprovals();
            var ticket = operation.Begin(link, 9);
            Require(ReferenceEquals(operation.Complete(ticket.Operation, true, 9, value => true), link),
                "Validate a link once");
            var more = new Link("source", "third").WithPorts("out", "in");
            var batch = new LinkBatch(model.Connections, new Link[] { link, more },
                LinkUniqueness.Undirected, null, null);
            Require(batch.Valid == 1 && batch.Duplicates == 1 && batch.Result(true).Count == 2, "Batch preview");
            Require(LinkComparison.Compare(model.Connections, batch.Result(true), true).Count == 1, "Compare");
            Require(new LinkTrace(batch.Result(true)).Follow(new LinkAddress("source", "out"), 1).Count == 2,
                "Trace by port");
            WpfLinks.Experimental.DirectInput.SetIsEnabled(view, true);
            WpfLinks.Experimental.DirectInput.SetGripRadius(view, 18);
            Require(!WpfLinks.Experimental.DirectInput.HasContact(view), "Contact adapter idle");
            WpfLinks.Experimental.DirectInput.SetIsEnabled(view, false);
            var heights = new RowHeightIndex(5, 40);
            heights[1] = 100;
            Require(heights.Offset(2) == 140 && heights.Find(90) == 1, "Variable rows");
            var keys = new ObservableCollection<string> { "a" };
            using (var mapped = new LinkSource<string>(keys,
                key => new Link(key, "sink"), (item, previous) => item.Source))
            {
                keys[0] = "b";
                mapped.Add(new Link("c", "sink"));
                Require(keys.Count == 2 && keys[1] == "c" && mapped[0].Source == "b", "Record mapping");
            }
            window.Close();
            app.Shutdown();
            Console.WriteLine("Passed on CLR " + Environment.Version + " with " + typeof(Link).Assembly.FullName);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void Drain()
    {
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
    }

    private static void Require(bool condition, string name)
    {
        if (!condition)
            throw new InvalidOperationException(name);
    }
}

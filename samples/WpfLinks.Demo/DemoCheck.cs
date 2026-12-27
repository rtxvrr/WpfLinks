// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    // Use the real window and its default template without taking focus or capturing input.
    private static void ShowOffScreen(Window window)
    {
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = window.Top = -10000;
        window.WindowStyle = WindowStyle.None;
        window.Opacity = 0;
        window.Show();
    }

    internal static void Run(MainWindow window, bool quick, bool input)
    {
        window.ContentRendered += Verify;
        ShowOffScreen(window);

        async void Verify(object? sender, EventArgs e)
        {
            window.ContentRendered -= Verify;
            try
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var host = window.Surface;
                var layer = AdornerLayer.GetAdornerLayer(host);
                var overlay = layer.GetAdorners(host).Single(a => a.GetType().Assembly == typeof(Links).Assembly);
                Rect[] Lines() => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(overlay))
                    .Select(i => ((DrawingVisual)VisualTreeHelper.GetChild(overlay, i)).ContentBounds)
                    .Where(b => !b.IsEmpty).ToArray();

                var initial = Lines();
                Require(initial.Length == 3 && !overlay.IsHitTestVisible, "Expected three initial links.");
                window.LinkMode.IsChecked = true;
                window.MicOffset.Value = 40;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Links.GetModifiers(host) == ModifierKeys.None, "The modifier binding did not change.");
                var moved = Lines();
                Require(moved[0] != initial[0] && moved[1] != initial[1] && moved[2] == initial[2],
                    "Moving the microphone should change only its two links.");
                window.Undo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Lines().Length == 2, "Undo should remove one link.");
                window.Reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Lines().SequenceEqual(initial) && Links.GetModifiers(host) == ModifierKeys.Shift,
                    "Reset should restore the original positions and gesture.");
                window.Outputs.ScrollToBottom();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(Lines().Length < 3, "The viewport should hide scrolled-out endpoints.");
                window.Close();
                HistoryCheck.Run();
                await CheckExplorer();
                await CheckStress();
                await CheckCompactDisplays();
                await CheckMarker();
                await CheckKeyboard(input);
                await CheckStyle();
                await CheckGallery(quick, input);
                Application.Current.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                Application.Current.Shutdown(1);
            }
        }
    }

    private static async Task CheckExplorer()
    {
        var demo = new ExplorerWindow();
        ShowOffScreen(demo);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var host = demo.Surface;
        var overlay = AdornerLayer.GetAdornerLayer(host).GetAdorners(host)
            .Single(a => a.GetType().Assembly == typeof(Links).Assembly);
        Rect Bounds(int index)
        {
            int selected = demo.RoutePicker.SelectedIndex;
            int position = selected < 0 || index < selected ? index :
                index == selected ? demo.Connections.Count - 1 : index - 1;
            return ((DrawingVisual)VisualTreeHelper.GetChild(overlay, position)).ContentBounds;
        }

        var original = demo.Connections[0];
        var collection = Links.GetConnections(host);
        demo.ContrastToggle.IsChecked = true;
        await Idle();
        Require(Links.GetHighContrast(host) == true && ReferenceEquals(collection, Links.GetConnections(host))
            && ReferenceEquals(demo.Resources["Ink"], SystemColors.WindowTextBrush), "The contrast palette did not change.");
        demo.ContrastToggle.IsChecked = false;
        await Idle();
        Require(Links.GetHighContrast(host) == null && ReferenceEquals(collection, Links.GetConnections(host)),
            "Changing themes replaced the model.");
        var first = Bounds(0);
        Require(demo.Connections.Count == 4 && Enumerable.Range(0, 4).All(i => !Bounds(i).IsEmpty),
            "Expected four visible links in the explorer.");
        var midpoint = new Point(first.X + first.Width / 2, first.Y + first.Height / 2);
        Require(ReferenceEquals(Links.HitTest(host, midpoint), original), "Could not pick the visible curve.");
        Require(Links.GetConnectionFilter(host)?.Invoke(original) == true, "Missing connection filter.");
        demo.GesturePicker.SelectedIndex = 0;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Links.GetModifiers(host) == ModifierKeys.None, "Plain drag was not enabled.");
        demo.GesturePicker.SelectedIndex = 3;
        await Idle();
        Require(demo.CustomGesture.IsVisible && demo.KeyPicker.Items.Contains(Key.None)
            && !demo.KeyPicker.Items.Contains(Key.Escape) && !demo.KeyPicker.Items.Contains(Key.LeftAlt),
            "The custom controls must reserve Escape and offer modifiers separately.");
        demo.HoldCtrl.IsChecked = demo.HoldAlt.IsChecked = demo.HoldShift.IsChecked = demo.HoldWin.IsChecked = true;
        demo.KeyPicker.SelectedItem = Key.F8;
        foreach (var button in Enum.GetValues<MouseButton>())
        {
            demo.ButtonPicker.SelectedItem = button;
            await Idle();
            Require(Links.GetModifiers(host) == (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift | ModifierKeys.Windows)
                && Links.GetActivationKey(host) == Key.F8 && Links.GetDragButton(host) == button,
                "The custom drag did not reach the host.");
        }
        demo.HoldCtrl.IsChecked = demo.HoldAlt.IsChecked = demo.HoldShift.IsChecked = demo.HoldWin.IsChecked = false;
        demo.KeyPicker.SelectedItem = Key.None;
        demo.ButtonPicker.SelectedItem = MouseButton.Right;
        await Idle();
        Require(Links.GetModifiers(host) == ModifierKeys.None && Links.GetActivationKey(host) == Key.None
            && Links.GetDragButton(host) == MouseButton.Right, "A right drag alone must work.");
        demo.GesturePicker.SelectedIndex = 2;
        demo.RoutePicker.SelectedIndex = 1;
        demo.ThicknessSlider.Value = 4;
        demo.ShapePicker.SelectedIndex = 1;
        demo.ColorPicker.SelectedIndex = 1;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Links.GetModifiers(host) == ModifierKeys.Control && Links.GetActivationKey(host) == Key.K
            && !demo.CustomGesture.IsVisible && Links.GetDragButton(host) == MouseButton.Left,
            "A preset must restore all parts of the gesture.");
        Require(Links.GetShape(host) == LinkShape.Straight && Links.GetThickness(host) == 4,
            "Missing style binding.");
        Require(ReferenceEquals(Links.GetSelectedLink(host), demo.Connections[1]), "Selection binding is stale.");
        demo.Sources[0].IsExpanded = false;
        demo.Destinations[0].IsExpanded = false;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(!Bounds(0).IsEmpty && Bounds(0).Top < first.Top && Bounds(0) != Bounds(1),
            "Collapsed links must be visible and separate.");
        demo.RoutePicker.SelectedIndex = 0;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(ReferenceEquals(Links.GetSelectedLink(host), original), "Selection lost the original child.");
        demo.FindTab.IsChecked = true;
        await CheckAccessibility(demo);
        demo.SearchBox.Text = "камера Video Capture";
        demo.SearchSide.SelectedIndex = 1;
        await Idle();
        Require(demo.Results.Items.Count == 1 && demo.Results.SelectedItem is ExplorerWindow.Match found &&
            ReferenceEquals(found.Link, original) && found.Spoken.Contains("closed"), "The hidden camera was not searchable.");
        demo.SearchSide.SelectedIndex = 2;
        Require(demo.Results.Items.Count == 0, "A source-only label matched a destination.");
        demo.SearchBox.Text = "предпросмотр";
        Require(demo.Results.Items.Count == 1, "A localized target label did not match.");
        demo.RevealResult.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(demo.Sources[0].IsExpanded && demo.Destinations[0].IsExpanded && !Bounds(0).IsEmpty &&
            ReferenceEquals(demo.RoutePicker.SelectedItem, original),
            "Reveal did not restore both branches.");
        demo.EditTab.IsChecked = true;
        demo.DeleteButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(demo.Connections.Count == 3 && !demo.Connections.Contains(original),
            "Delete removed the wrong connection.");
        demo.UndoButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(demo.Connections.Count == 4 && ReferenceEquals(demo.Connections[0], original),
            "Undo did not restore the original instance.");
        demo.RedoButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(demo.Connections.Count == 3 && !demo.Connections.Contains(original),
            "Redo did not replay the deletion.");
        demo.Close();
    }

    private static async Task CheckEdits(ExplorerWindow demo)
    {
        var host = demo.Surface;
        var initial = demo.Connections.ToArray();
        var link = initial[0];
        var reverse = new Link(link.Target, link.Source).WithPorts(link.TargetPort, link.SourcePort);
        Require(Links.GetCreateCommand(host) == demo.History && Links.GetReconnectCommand(host) == demo.History &&
            Links.GetDeleteCommand(host) == demo.History, "The editor did not bind its commands.");
        demo.DirectionPicker.SelectedIndex = 1;
        Require(Links.Create(host, reverse).Code == "duplicate", "A reverse pair bypassed undirected mode.");
        demo.PairPicker.SelectedIndex = 1;
        Require(Links.Create(host, reverse).IsAllowed, "Directed mode rejected a reverse pair.");
        demo.PairPicker.SelectedIndex = 2;
        var parallel = reverse.WithId("probe");
        Require(Links.Create(host, parallel).IsAllowed && ReferenceEquals(Links.GetSelectedLink(host), parallel),
            "The parallel connection lost its identity.");
        demo.LockToggle.IsChecked = true;
        Require(!Links.DeleteSelected(host), "The locked editor deleted a connection.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(demo.ErrorLabel.IsVisible && demo.ErrorLabel.Text.Length > 0, "The refusal was not displayed.");
        demo.LockToggle.IsChecked = false;
        demo.ConflictToggle.IsChecked = true;
        Require(!Links.DeleteSelected(host) && Links.GetLastResult(host)?.Code == "version-conflict",
            "The simulated conflict did not cancel deletion.");
        Require(Links.DeleteSelected(host) && ReferenceEquals(demo.Connections[^1], reverse),
            "Deleting a parallel connection removed a neighbor.");
        for (int i = 0; i < 3; i++)
            demo.UndoButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        demo.PairPicker.SelectedIndex = 0;
        demo.DirectionPicker.SelectedIndex = 2;
        var incompatible = new Link("Feed 1", "Output 2").WithPorts("Out", "In");
        demo.PairPicker.SelectedIndex = 2;
        Require(Links.Create(host, incompatible).Code == "type", "Odd and even ports were matched.");
        demo.DirectionPicker.SelectedIndex = 0;
        demo.CapacityPicker.SelectedIndex = 1;
        var single = initial.First(candidate => initial.Count(item => item.Target == candidate.Target) == 1);
        var replacement = single with { Source = "Feed 2500" };
        Require(Links.Create(host, replacement).Code == "capacity", "A full port accepted an extra connection.");
        demo.CapacityPicker.SelectedIndex = 2;
        Require(Links.Create(host, replacement).IsAllowed && demo.Connections.Count == initial.Length,
            "Replacing the current occupant should keep the count.");
        demo.History.Undo();
        Require(initial.SequenceEqual(demo.Connections, ReferenceEqualityComparer.Instance),
            "Undo did not restore the original ordering.");
        demo.PairPicker.SelectedIndex = demo.CapacityPicker.SelectedIndex = 0;
        demo.History.Clear();
        demo.RoutePicker.SelectedIndex = 0;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    }

    private static async Task CheckTwoClicks(ExplorerWindow demo)
    {
        var host = demo.Surface;
        var initial = demo.Connections.ToArray();
        bool Realized(string id) => ExplorerWindow.Descendants(host).Any(row => Links.GetId(row) == id);
        Require(!Links.GetTwoStep(host) && Links.GetAllowReconnect(host) && Links.GetHighlightTargets(host),
            "The editing options did not load.");
        demo.TwoStepToggle.IsChecked = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Links.GetTwoStep(host) && Realized("Feed 1"), "The first source is unavailable.");
        Require(Links.ChooseEndpoint(host, "Feed 1", "Out"), "Could not start a two-click connection.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Links.GetPendingSource(host) == "Feed 1" && Links.GetPendingPort(host) == "Out" &&
            demo.PendingLabel.Text.Contains("Feed 1") && demo.Connections.Count == initial.Length,
            "The first click did not leave a draft.");
        demo.CancelEditButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(Links.GetPendingSource(host) == null && demo.Connections.Count == initial.Length,
            "Cancel did not discard the draft.");

        Require(Links.ChooseEndpoint(host, "Feed 1", "Out"), "Could not restart the draft.");
        demo.JumpEndButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(!Realized("Feed 1") && Realized("Output 2500") && Links.GetPendingSource(host) == "Feed 1",
            "Recycling the source row lost the draft.");
        Require(Links.ChooseEndpoint(host, "Output 2500", "In"), "The second click failed.");
        var link = demo.Connections[^1];
        Require(demo.Connections.Count == initial.Length + 1 && link.Source == "Feed 1" && link.SourcePort == "Out" &&
            link.Target == "Output 2500" && link.TargetPort == "In" && Links.GetPendingSource(host) == null,
            "The two clicks did not create exactly one route between the intended ports.");
        demo.UndoButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(initial.SequenceEqual(demo.Connections, ReferenceEqualityComparer.Instance),
            "Undo did not restore the original stress data.");
        demo.History.Clear();
        demo.TwoStepToggle.IsChecked = false;
        demo.RoutePicker.SelectedIndex = 0;
        demo.JumpTopButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Realized("Feed 1") && !Realized("Output 2500") && !Links.GetTwoStep(host),
            "The original viewport or gesture was not restored.");
    }

    private static async Task CheckStress()
    {
        var demo = new ExplorerWindow(stress: true);
        ShowOffScreen(demo);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var host = demo.Surface;
        var overlay = AdornerLayer.GetAdornerLayer(host).GetAdorners(host)
            .Single(a => a.GetType().Assembly == typeof(Links).Assembly);
        int CountPaths()
        {
            // Only the guide and the port layer may have empty bounds.
            int paths = VisualTreeHelper.GetChildrenCount(overlay) - 2;
            Require(Enumerable.Range(0, paths).All(i =>
                !((DrawingVisual)VisualTreeHelper.GetChild(overlay, i)).ContentBounds.IsEmpty),
                "A hidden path kept a drawing.");
            return paths;
        }
        int Realized() => ExplorerWindow.Descendants(host).Count(x => Links.GetId(x) != null);
        void CheckVirtualization()
        {
            var count = Realized();
            Require(count is > 5 and < 150, $"Unexpected number of realized endpoints: {count}.");
        }
        bool RealizedId(string id) => ExplorerWindow.Descendants(host).Any(x => Links.GetId(x) == id);
        Require(demo.StressLeft.Items.Count == 2600 && demo.StressRight.Items.Count == 2600,
            "Expected 2,500 rows and 100 headers per side.");
        Require(demo.Connections.Count == 200 && demo.Connections.Distinct().Count() == 200,
            "Expected 200 unique pairs.");
        await CheckEdits(demo);
        await CheckTwoClicks(demo);
        Require(Links.GetAutoScroll(host) && Links.GetExpandOnHover(host) &&
            Links.GetHoverDelay(host) == TimeSpan.FromMilliseconds(550), "Missing drag assistance.");
        demo.AutoScrollToggle.IsChecked = demo.ExpandToggle.IsChecked = false;
        demo.DelaySlider.Value = 850;
        Require(!Links.GetAutoScroll(host) && !Links.GetExpandOnHover(host) &&
            Links.GetHoverDelay(host) == TimeSpan.FromMilliseconds(850), "Drag settings did not change.");
        demo.AutoScrollToggle.IsChecked = demo.ExpandToggle.IsChecked = true;
        demo.DelaySlider.Value = 550;
        var groupState = Links.GetGroupExpanded(host)!;
        var expand = Links.GetGroupExpansionChanged(host)!;
        expand("Hub 1", false);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(groupState("Hub 1") == false && groupState("Output 1") == null && !RealizedId("Output 1"),
            "The hover adapter did not collapse a group.");
        expand("Hub 1", true);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(groupState("Hub 1") == true && RealizedId("Output 1"), "The hover adapter did not reveal a child.");
        Require(demo.ConnectionFilter(new Link("Rack 1", "Hub 1")) &&
            !demo.ConnectionFilter(new Link("Hub 1", "Rack 1")), "Group direction check failed.");
        Require(Links.GetShowOffscreenLinks(host) && Links.GetAllowElementDrag(host) &&
            Links.GetBundleGroupLinks(host), "Stress settings did not load.");
        CheckVirtualization();
        int controls = Realized();
        int initial = CountPaths();
        var exported = System.Xml.Linq.XDocument.Parse(System.Text.Encoding.UTF8.GetString(demo.VisibleSvg()));
        System.Xml.Linq.XNamespace svg = "http://www.w3.org/2000/svg";
        Require(exported.Descendants(svg + "g").Count() == initial &&
            exported.Descendants(svg + "circle").Any() && !exported.Descendants(svg + "text").Any(),
            "Export must contain exactly the visible paths and their continuations.");
        Require(demo.Connections.Count(link => Links.GetStatus(host, link) is
            LinkStatus.Visible or LinkStatus.Continuation) == initial, "Route status disagrees with the drawing.");
        demo.StatsTab.IsChecked = true;
        await Idle();
        Require(demo.PathCount.Text == $"{initial} paths" && demo.PathReport.Text.Contains("Continuation"),
            "The snapshot dropped the continuation paths.");
        var sample = ExplorerWindow.Intervals.Measure(Enumerable.Range(1, 100).Reverse().Select(i => (double)i).ToList());
        Require(sample is { P50: 50, P95: 95, P99: 99, Peak: 100, Slow: 67, Mean: 50.5 },
            "Callback interval percentiles must use nearest ranks.");
        Require(initial >= 12, $"Expected visible routes plus continuations, got {initial}.");
        demo.OffscreenToggle.IsChecked = false;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        int inside = CountPaths();
        Require(inside >= 6 && inside < initial, $"Expected fewer visible paths, got {inside} of {initial}.");
        demo.OffscreenToggle.IsChecked = true;
        var direct = new Link("Rack 1", "Hub 1") { SourcePort = "Group", TargetPort = "Group" };
        demo.Connections.Add(direct);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(CountPaths() == initial + 1, "The group-to-group route is missing.");
        demo.Sources[0].IsExpanded = demo.Destinations[0].IsExpanded = false;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Links.GetBundleMembers(host, direct).Count >= 7, "Group links did not join the same path.");
        demo.Connections.Remove(direct);
        demo.Sources[0].IsExpanded = demo.Destinations[0].IsExpanded = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(CountPaths() == initial, "Group expansion did not restore the original rows.");
        demo.RoutePicker.SelectedIndex = 6;
        var distant = demo.Connections[6];
        Require(!RealizedId(distant.Target), "Expected a distant endpoint.");
        demo.ShowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(RealizedId(distant.Source) && RealizedId(distant.Target), "Show endpoints did not realize both rows.");
        Require(CountPaths() > 0 && ReferenceEquals(Links.GetSelectedLink(host), distant) &&
            ((DrawingVisual)VisualTreeHelper.GetChild(overlay, CountPaths() - 1)).Drawing.Children
                .OfType<GeometryDrawing>().Any(d => d.Pen?.Brush == Links.GetSelectionStroke(host)),
            "The selected path is missing after recycling.");
        CheckVirtualization();
        demo.DenseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var bundles = CountPaths();
        Require(bundles is > 1 and <= 25 && demo.StressLeft.Items.Count == 100,
            $"Expected a dense set of bundled links, got {bundles}.");
        var members = Links.GetBundleMembers(host, demo.Connections[0]);
        Require(Links.GetStatus(host, members[1]) == LinkStatus.Bundled, "Missing bundle status.");
        Require(members.Count > 1 && demo.NextButton.IsVisible, "Expected a bundle picker.");
        demo.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(ReferenceEquals(Links.GetSelectedLink(host), members[1]), "Bundle selection failed.");
        Click(demo.Snapshot);
        Require(demo.SelectedReport.Text.Contains("Bundled") && demo.PathCount.Text == $"{bundles} paths",
            "The selected member lost its shared drawing in the snapshot.");
        demo.BundleToggle.IsChecked = false;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(!demo.NextButton.IsVisible, "A stale bundle picker is still visible.");
        Require(CountPaths() == 200, $"Expected all 200 paths, got {CountPaths()}.");
        for (int i = 0; i < demo.ShapePicker.Items.Count; i++)
        {
            demo.ShapePicker.SelectedIndex = i;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(CountPaths() == 200, $"Missing paths for shape {i}.");
            var document = System.Xml.Linq.XDocument.Parse(System.Text.Encoding.UTF8.GetString(demo.VisibleSvg()));
            Require(document.Descendants(svg + "g").Count() == 200, $"SVG lost paths for shape {i}.");
        }
        demo.ReduceMotion.IsChecked = true;
        demo.ScrollButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(demo.Timing.Text == "Motion off" && Equals(demo.ScrollButton.Content, "Test scroll"),
            "Reduced motion started the animation.");
        demo.ReduceMotion.IsChecked = false;
        demo.ScrollButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(180);
        if (Equals(demo.ScrollButton.Content, "Stop"))
            demo.ScrollButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(Equals(demo.ScrollButton.Content, "Test scroll") && demo.Snapshot.IsEnabled,
            "Could not stop the scroll test.");
        if (demo.PinRun.IsEnabled)
        {
            Click(demo.PinRun);
            Require(demo.PinnedRun.Text.Contains("p99") && demo.PinnedRun.Text == demo.CurrentRun.Text,
                "The pinned intervals differ from the selected sample.");
        }
        demo.EditTab.IsChecked = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CheckVirtualization();
        demo.Close();
        Console.WriteLine($"Stress demo: {controls} realized, {initial} paths, {inside} on screen, {bundles} bundles, 200 separate paths.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

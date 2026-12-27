// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace WpfLinks.Demo;

public partial class WindowsPage : UserControl
{
    internal Handoff Local { get; }
    internal Handoff Remote { get; private set; }
    internal bool FocusPreserved { get; private set; }
    private readonly Handoff inline;
    private Window? child;
    private Popup? popup;
    private bool comparing;
    private bool Separate => popup != null || child != null;

    public WindowsPage()
    {
        InitializeComponent();
        Local = new Handoff("A17", false, Report);
        inline = Remote = new Handoff("A17", true, Report);
        LeftCard.Content = Local;
        RightCard.Content = inline;
        Loaded += (_, _) => RefreshAfterLayout();
        Unloaded += (_, _) => ClosePeerView();
        Verdict.Text = "The two views start in one window. The optional overlay lasts less than a second.";
    }

    private void OpenPopup(object sender, RoutedEventArgs e) => Open(true);
    private void OpenChild(object sender, RoutedEventArgs e) => Open(false);
    private void Check(object sender, RoutedEventArgs e) => Report();
    private void CloseRemote(object sender, RoutedEventArgs e) => ClosePeerView();

    private void Open(bool usePopup)
    {
        ClosePeerView();
        var focus = Keyboard.FocusedElement;
        Remote = new Handoff("A17", true, Report);
        RightCard.Content = null;
        var card = new Border
        {
            BorderThickness = new Thickness(1), BorderBrush = SystemColors.HighlightBrush,
            Background = SystemColors.WindowBrush, Child = Remote,
            Width = Slot.ActualWidth, Height = Slot.ActualHeight
        };
        if (usePopup)
        {
            PeerTitle.Text = "Popup";
            popup = new Popup { PlacementTarget = Slot, Placement = PlacementMode.Relative,
                StaysOpen = true, Child = card, IsOpen = true };
        }
        else
        {
            PeerTitle.Text = "Owned window";
            var origin = Local.Source!.CompositionTarget.TransformFromDevice.Transform(Slot.PointToScreen(default));
            child = new Window
            {
                Title = "A17 · WpfLinks", Owner = Window.GetWindow(this), Content = card,
                SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
                ShowActivated = false, ShowInTaskbar = false, Left = origin.X, Top = origin.Y
            };
            child.Closed += ChildClosed;
            child.Show();
        }
        Verdict.Text = "Both views have their own route. Press each button to confirm delivery.";
        RefreshAfterLayout(focus);
    }

    private void ChildClosed(object? sender, EventArgs e)
    {
        child = null;
        ClosePeerView();
    }

    private void ClosePeerView()
    {
        if (popup != null)
        {
            popup.IsOpen = false;
            popup.Child = null;
            popup = null;
        }
        if (child != null)
        {
            child.Closed -= ChildClosed;
            if (child.IsVisible)
                child.Close();
            child = null;
        }
        PeerTitle.Text = "Paired view";
        RightCard.Content = Remote = inline;
        RefreshAfterLayout();
    }

    private void RefreshAfterLayout(IInputElement? focus = null)
    {
        var card = Remote;
        Dispatcher.InvokeAsync(() =>
        {
            if (!IsLoaded || Remote != card)
                return;
            FocusPreserved = ReferenceEquals(focus, Keyboard.FocusedElement);
            Report();
        }, DispatcherPriority.ContextIdle);
    }

    private void Report()
    {
        Overlay.IsEnabled = Separate && !comparing;
        ClosePeer.IsEnabled = Separate;
        if (Local.Source == null || Remote.Source == null)
            return;
        bool paths = Local.VerifyLocal() && Remote.VerifyLocal();
        bool distinct = Local.Source != Remote.Source;
        string pointer = !distinct ? "inline" : OverlayTrial.ReceivesPointer(Local) &&
            OverlayTrial.ReceivesPointer(Remote) ? "both endpoints" : "obstructed";
        Status.Text = $"{(distinct ? "Two windows" : "Inline preview")}   ·   Send {Local.Invocations}   ·   Receive {Remote.Invocations}";
        Results.Text = $"Paths, button hits and automation {(paths ? "passed" : "unavailable")}" +
            $"   ·   DPI {Local.Scale:P0} / {Remote.Scale:P0}   ·   Native hits {pointer}" +
            (distinct ? $"   ·   Focus on open {(FocusPreserved ? "preserved" : "changed")}" : "");
    }

    private async void Trial(object sender, RoutedEventArgs e) => await CompareOverlay();

    internal async Task CompareOverlay()
    {
        comparing = true;
        Overlay.IsEnabled = false;
        try
        {
            Verdict.Text = await OverlayTrial.Compare(Window.GetWindow(this), Local, Remote);
        }
        catch (InvalidOperationException)
        {
            Verdict.Text = "Overlay rejected. A view closed before the comparison completed.";
        }
        finally
        {
            comparing = false;
            Report();
        }
    }
}

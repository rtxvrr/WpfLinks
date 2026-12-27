// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class ContactPage : UserControl
{
    internal ObservableCollection<Link> Routes { get; } = [];
    private int sequence, touch, stylus;

    public ContactPage()
    {
        InitializeComponent();
        Clips.ItemsSource = Enumerable.Range(1, 200).Select(i => $"Clip {i:000}").ToList();
        Routes.CollectionChanged += (_, _) => Update();
        Links.SetNewLinkId(Host, () => $"C{++sequence}");
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "out" ? PortDirection.Output : PortDirection.Input));
        Links.SetEndpointExists(Host, (id, port) => port == "out" ? Clips.Items.Contains(id) :
            port == "in" && id is "Live" or "Preview" or "Archive");
        Links.SetConnections(Host, Routes);
        Host.AddHandler(GotTouchCaptureEvent, new EventHandler<TouchEventArgs>((_, e) =>
        {
            if (e.TouchDevice.Captured == Host && DirectInput.HasContact(Host))
                ++touch;
            Update();
        }), true);
        Host.AddHandler(GotStylusCaptureEvent, new StylusEventHandler((_, e) =>
        {
            if (e.StylusDevice.Captured == Host && e.StylusDevice.TabletDevice.Type == TabletDeviceType.Stylus &&
                DirectInput.HasContact(Host))
                ++stylus;
            Update();
        }), true);
        Host.AddHandler(LostTouchCaptureEvent, new EventHandler<TouchEventArgs>((_, _) => Dispatcher.InvokeAsync(Update)), true);
        Host.AddHandler(LostStylusCaptureEvent, new StylusEventHandler((_, _) => Dispatcher.InvokeAsync(Update)), true);
        Links.AddEditRejectedHandler(Host, (_, _) => Update());
        Update();
    }

    private void Update()
    {
        Totals.Text = $"{Routes.Count} routes   ·   {touch} touch captures   ·   {stylus} pen captures";
        Status.Text = DirectInput.HasContact(Host) ? "Contact active" :
            Links.GetPendingSource(Host) is { } source ? $"Waiting for a target from {source}" :
            Links.GetLastResult(Host) is { IsAllowed: false } result ? result.Message : "No captured contact";
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Links.CancelEdit(Host);
        Update();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        Links.CancelEdit(Host);
        Links.ClearResult(Host);
        touch = stylus = sequence = 0;
        Routes.Clear();
    }
}

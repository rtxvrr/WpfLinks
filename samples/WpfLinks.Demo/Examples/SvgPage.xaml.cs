// SPDX-License-Identifier: MPL-2.0
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class SvgPage : UserControl
{
    private readonly Link shareable = new Link("redactedSource", "redactedTarget").WithId("internalId");
    private bool scheduled;

    public SvgPage()
    {
        InitializeComponent();
        Links.SetConnections(Host, [shareable, new Link("internalSource", "internalTarget"), new Link("absent", "absentTarget")]);
        Links.SetStyleResolver(Host, item => ReferenceEquals(item, shareable)
            ? new LinkAppearance { Label = "Mix & send", StartMarker = LinkMarker.Ring, EndMarker = LinkMarker.Arrow }
            : new LinkAppearance { Label = "Internal only", Dashed = true, Stroke = Brushes.Teal, Shape = LinkShape.Arc });
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "This example has a fixed export policy."));
        Allow.Checked += Refresh;
        Allow.Unchecked += Refresh;
        Hide.Checked += SetVisibility;
        Hide.Unchecked += SetVisibility;
        Host.SizeChanged += (_, _) => Schedule();
        Loaded += (_, _) => Schedule();
    }

    private void SetVisibility(object sender, RoutedEventArgs e)
    {
        Upper.Visibility = Hide.IsChecked == true ? Visibility.Hidden : Visibility.Visible;
        Schedule();
    }

    private void Schedule()
    {
        if (scheduled)
            return;
        scheduled = true;
        Dispatcher.InvokeAsync(() => { scheduled = false; if (IsLoaded) Capture(); }, DispatcherPriority.ContextIdle);
    }

    private void Refresh(object sender, RoutedEventArgs e) => Capture();

    internal byte[] Capture()
    {
        Links.Synchronize(Host);
        var scene = LinkScene.Capture(Host, link => Allow.IsChecked == true && ReferenceEquals(link, shareable));
        var bytes = SceneSvg.Render(scene);
        Markup.Text = Encoding.UTF8.GetString(bytes);
        Message.Text = $"{scene.Paths.Count} paths   ·   {scene.Paths.Count(p => p.Label != null)} approved labels" +
            $"   ·   {bytes.Length:N0} bytes   ·   No control contents or record IDs";
        return bytes;
    }

    private void Export(object sender, RoutedEventArgs e) => Message.Text = SceneSvg.Save(Window.GetWindow(this), Capture());
}

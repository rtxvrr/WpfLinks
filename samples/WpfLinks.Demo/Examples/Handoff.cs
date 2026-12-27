// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;

namespace WpfLinks.Demo;

// Each presentation source draws its own half. Only a logical handoff name crosses the boundary.
internal sealed class Handoff : AdornerDecorator
{
    internal Grid Host { get; } = new() { Background = SystemColors.WindowBrush };
    internal Button Port { get; }
    internal Link Segment { get; }
    internal int Invocations { get; private set; }

    internal Handoff(string name, bool target, Action report)
    {
        Port = new Button
        {
            Content = target ? "Receive" : "Send",
            Width = 96, Height = 38,
            HorizontalAlignment = target ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0)
        };
        var badge = new Border
        {
            Background = SystemColors.HighlightBrush, Padding = new Thickness(9, 6, 9, 6),
            HorizontalAlignment = target ? HorizontalAlignment.Left : HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(5),
            Child = new TextBlock { Text = name, Foreground = SystemColors.HighlightTextBrush }
        };
        AutomationProperties.SetName(Port, (target ? "Receive from " : "Send to ") + name);
        AutomationProperties.SetHelpText(Port, "Route continues in the paired view.");
        Links.SetId(Port, "terminal");
        Links.SetId(badge, "handoff");
        Host.Children.Add(Port);
        Host.Children.Add(badge);
        Segment = target ? new Link("handoff", "terminal") : new Link("terminal", "handoff");
        Links.SetConnections(Host, [Segment]);
        Links.SetStyleResolver(Host, _ => new LinkAppearance { EndMarker = LinkMarker.Arrow });
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "The two views share a fixed route."));
        Port.Click += (_, _) => { Invocations++; report(); };
        Child = Host;
        MinHeight = 86;
    }

    internal HwndSource? Source => PresentationSource.FromVisual(Port) as HwndSource;
    internal Point Middle => new(Port.ActualWidth / 2, Port.ActualHeight / 2);
    internal Point ScreenPoint => Port.PointToScreen(Middle);
    internal double Scale => VisualTreeHelper.GetDpi(Port).PixelsPerDip;

    internal bool VerifyLocal()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(Port);
        return Links.GetPath(Host, Segment) != null && peer?.GetName() == AutomationProperties.GetName(Port) &&
            peer?.GetPattern(PatternInterface.Invoke) is IInvokeProvider &&
            Host.InputHitTest(Port.TranslatePoint(Middle, Host)) is DependencyObject hit &&
            (hit == Port || Port.IsAncestorOf(hit)) && Scale > 0 &&
            (Port.PointFromScreen(ScreenPoint) - Middle).Length <= 1;
    }
}

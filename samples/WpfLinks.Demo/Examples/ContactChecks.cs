// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckContacts(GalleryWindow gallery, bool input)
    {
        var page = await Page<ContactPage>(gallery, "contact");
        var viewer = ExplorerWindow.Descendants(page.Clips).OfType<ScrollViewer>().First();
        page.Radius.Value = 24;
        page.Steps.IsChecked = true;
        await Idle();
        Require(DirectInput.GetIsEnabled(page.Host) && DirectInput.GetGripRadius(page.Host) == 24 &&
            viewer.PanningMode == PanningMode.VerticalOnly, "Grip settings did not reach the contact fixture.");
        Require(Links.ChooseEndpoint(page.Host, "Clip 001", "out"), "Could not arm a visible grip.");
        viewer.ScrollToBottom();
        await Idle();
        Require(Links.ChooseEndpoint(page.Host, "Preview", "in") && page.Routes.Count == 1,
            "The two-tap model did not survive recycling.");
        Click(page.Reset);
        Require(page.Routes.Count == 0 && !DirectInput.HasContact(page.Host), "Contact fixture did not reset.");
        if (!input)
            return;
        viewer.ScrollToTop();
        page.Steps.IsChecked = false;
        await Idle();
        var host = page.Host;
        FrameworkElement Port(string id) => ExplorerWindow.Descendants(host).Single(x => Links.GetId(x) == id);
        var source = Port("Clip 001");
        var target = Port("Live");
        var start = source.TranslatePoint(new Point(source.ActualWidth, source.ActualHeight / 2), host);
        var end = target.TranslatePoint(new Point(0, target.ActualHeight / 2), host);
        using var finger = new TestContact(host);
        for (int i = 0; i < 20; ++i)
        {
            finger.Send(TouchAction.Down, start);
            Require(finger.Captured == host && DirectInput.HasContact(host), "The grip did not capture the contact.");
            finger.Send(TouchAction.Move, end);
            finger.Send(TouchAction.Up, end);
            Require(finger.Captured == null && !DirectInput.HasContact(host) && page.Routes.Count == i + 1,
                "A routed touch yielded the wrong number of records.");
        }
        finger.Send(TouchAction.Down, start);
        finger.Capture(null);
        await Idle();
        finger.Send(TouchAction.Up, end);
        Require(page.Routes.Count == 20 && !DirectInput.HasContact(host), "Touch capture loss left a draft.");
    }

    // Only the input runner creates a WPF contact. Its events are routed to this sample host.
    private sealed class TestContact : TouchDevice, IDisposable
    {
        private readonly FrameworkElement host;
        private Point point;
        private TouchAction action;

        internal TestContact(FrameworkElement host) : base(1974)
        {
            this.host = host;
            SetActiveSource(PresentationSource.FromVisual(host));
            Activate();
        }

        public override TouchPoint GetTouchPoint(IInputElement relativeTo)
        {
            var owner = relativeTo as UIElement ?? (UIElement)ActiveSource.RootVisual;
            var at = host.TranslatePoint(point, owner);
            return new TouchPoint(this, at, new Rect(at, new Size(1, 1)), action);
        }

        public override TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo) =>
            [GetTouchPoint(relativeTo)];

        internal void Send(TouchAction kind, Point at)
        {
            action = kind;
            point = at;
            host.RaiseEvent(new TouchEventArgs(this, Environment.TickCount)
            {
                RoutedEvent = kind switch
                {
                    TouchAction.Down => UIElement.PreviewTouchDownEvent,
                    TouchAction.Move => UIElement.PreviewTouchMoveEvent,
                    _ => UIElement.PreviewTouchUpEvent
                }
            });
        }

        public void Dispose()
        {
            Capture(null);
            Deactivate();
        }
    }
}

// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckWindows(GalleryWindow gallery, bool input)
    {
        var preview = await Page<WindowsPage>(gallery, "windows");
        Require(preview.Local.VerifyLocal() && preview.Remote.VerifyLocal() &&
            preview.Local.Source == preview.Remote.Source, "The paired in-window preview lost a route.");
        Click(preview.Local.Port);
        Click(preview.Remote.Port);
        Require(preview.Local.Invocations == 1 && preview.Remote.Invocations == 1, "The peer command went to the wrong view.");

        // WPF can position popups inside the desktop work area even for an offscreen owner.
        if (!input || Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
            return;
        var runner = new GalleryWindow("windows")
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0, WindowStyle = WindowStyle.None,
            Width = 1000, Height = 660, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false
        };
        try
        {
            runner.Show();
            var page = await Page<WindowsPage>(runner, "windows");
            foreach (var button in new[] { page.ShowPopup, page.ShowWindow })
            {
                Keyboard.Focus(page.Local.Port);
                await Idle();
                Click(button);
                await Idle();
                Require(page.Local.Source != page.Remote.Source && page.Local.VerifyLocal() && page.Remote.VerifyLocal(),
                    "A separate presentation source lost its route, DPI round trip, hit or automation peer.");
                var peer = UIElementAutomationPeer.CreatePeerForElement(page.Remote.Port);
                ((IInvokeProvider)peer!.GetPattern(PatternInterface.Invoke)!).Invoke();
                await Idle();
                Require(page.Remote.Invocations == 1 && page.Local.Invocations == 0,
                    "UI Automation reached the wrong window.");
                await page.CompareOverlay();
                Require(page.Verdict.Text.StartsWith("Overlay ", StringComparison.Ordinal), "Missing overlay verdict.");
                Console.WriteLine($"Boundary {button.Content}: {page.Results.Text}. {page.Verdict.Text}");
                Click(page.ClosePeer);
                await Idle();
                Require(page.Local.Source == page.Remote.Source && page.Remote.VerifyLocal(), "A peer remained attached.");
            }
        }
        finally { runner.Close(); }
    }
}

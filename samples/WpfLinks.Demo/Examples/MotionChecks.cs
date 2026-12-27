// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckMotion(GalleryWindow gallery)
    {
        var page = await Page<MotionPage>(gallery, "motion");
        var host = page.Host;
        Require(Links.GetPortTemplate(host) != null && Links.GetPorts(page.Field)![0].Template != null,
            "The host template or its per-port override is missing.");
        Require(Links.GetTransitionDuration(host) == TimeSpan.FromMilliseconds(360), "Incorrect duration.");
        Click(page.Connect);
        await Idle();
        Require(Links.GetConnections(host)!.Count == 2, "The second example was not added.");
        page.Shape.SelectedIndex = 1;
        await Idle();
        page.Animate.IsChecked = false;
        await Idle();
        Require(Links.GetTransitionDuration(host) == TimeSpan.Zero && Links.GetShape(host) == LinkShape.Arc,
            "Disabling transitions should settle the current shape.");
        foreach (var path in LinkScene.Capture(host).Paths)
        {
            var curve = PathGeometry.CreateFromGeometry(path.Stroke).Clone();
            foreach (var figure in curve.Figures)
                figure.IsFilled = true;
            curve.GetPointAtFractionLength(.5, out var middle, out _);
            Require(Links.HitTest(host, middle) != null, $"A displayed curve missed its hit target at {middle}.");
        }
        page.Templates.IsChecked = false;
        await Idle();
        Require(Links.GetPortTemplate(host) == null && Links.GetPorts(page.Field)![0].Template == null,
            "Template toggling did not restore standard ports.");
        page.Animate.IsChecked = true;
        page.Templates.IsChecked = true;
        Click(page.Remove);
        await Idle();
        Require(LinkScene.Capture(host).Paths.Count == 1, "The removed link remained in the scene.");
        page.Contrast.IsChecked = true;
        await Idle();
        Require(Links.GetHighContrast(host) == true, "The contrast override was ignored.");
    }
}

// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks;

internal sealed partial class LinkSession
{
    internal LinkScene CaptureScene(Predicate<Link>? allowLabel) => overlay.CaptureScene(allowLabel);
}

internal sealed partial class LinkAdorner
{
    internal LinkScene CaptureScene(Predicate<Link>? allowLabel)
    {
        EnsureFresh();
        var paths = new List<ScenePath>(lines.Count);
        var area = new Rect(host.RenderSize);
        if (!host.IsVisible || host.Opacity <= 0 || area.Width <= 0 || area.Height <= 0)
            return new LinkScene(host.RenderSize, paths);
        foreach (int i in paintOrder)
            lines[i].Capture(paths, area, links[i], allowLabel);
        if (trunks != null)
            foreach (var trunk in trunks.Values)
                trunk.Drawing.Capture(paths, area, null, null);
        return new LinkScene(host.RenderSize, paths);
    }

    private sealed partial class Line
    {
        internal void Capture(List<ScenePath> target, Rect area, Link? link, Predicate<Link>? allowLabel)
        {
            if (path == null || pen == null || !hitBounds.IntersectsWith(area))
                return;
            Color? tint = (pen.Brush as SolidColorBrush)?.Color;
            double opacity = Visual.Opacity * pen.Brush.Opacity;
            if (opacity <= 0 || tint?.A == 0)
                return;
            target.Add(new ScenePath(decorated?.Stroke ?? path)
            {
                Color = tint,
                Thickness = pen.Thickness,
                Opacity = opacity,
                Dashed = dashed,
                StartMarker = decorated?.Start,
                EndMarker = decorated?.End,
                Continuation = startMarker ? previous?.Start : endMarker ? previous?.End : null,
                Clip = Visual.Clip,
                Label = link != null && Label is { } caption && area.IntersectsWith(caption.Bounds) &&
                    allowLabel?.Invoke(link) == true ? caption : null
            });
        }
    }
}

// SPDX-License-Identifier: MPL-2.0
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the duration of a connection's visual transition.</summary>
    public static readonly DependencyProperty TransitionDurationProperty = DependencyProperty.RegisterAttached(
        "TransitionDuration", typeof(TimeSpan), typeof(Links), new PropertyMetadata(TimeSpan.Zero, StyleChanged),
        value => value is TimeSpan time && time >= TimeSpan.Zero && time <= TimeSpan.FromSeconds(2));

    /// <summary>Gets the transition duration. Zero disables motion.</summary>
    public static TimeSpan GetTransitionDuration(FrameworkElement host) =>
        (TimeSpan)host.GetValue(TransitionDurationProperty);

    /// <summary>Sets the duration for fades and curve changes, from zero to two seconds.
    /// Windows animation preferences and high contrast take precedence.</summary>
    public static void SetTransitionDuration(FrameworkElement host, TimeSpan value) =>
        host.SetValue(TransitionDurationProperty, value);

    /// <summary>Identifies the default template used by visible named ports.</summary>
    public static readonly DependencyProperty PortTemplateProperty = DependencyProperty.RegisterAttached(
        "PortTemplate", typeof(DataTemplate), typeof(Links), new PropertyMetadata(null, StyleChanged));

    /// <summary>Gets the default template on a host.</summary>
    public static DataTemplate? GetPortTemplate(FrameworkElement host) =>
        (DataTemplate?)host.GetValue(PortTemplateProperty);

    /// <summary>Sets a decorative template with the current port as its data context.
    /// An individual port can override it with <see cref="Port.Template"/>.</summary>
    public static void SetPortTemplate(FrameworkElement host, DataTemplate? value) =>
        host.SetValue(PortTemplateProperty, value);
}

internal sealed partial class LinkAdorner
{
    private static readonly DependencyProperty AnimationsAllowed =
        ThemeProperty("AnimationsAllowed", typeof(bool), true);

    private Motion? motion;
    private bool animateNew;
    internal Func<TimeSpan>? MotionClock { get; set; }
    internal void AdvanceMotion() => motion?.Tick();

    private void ReadMotion()
    {
        var duration = Links.GetTransitionDuration(host);
        if (duration == TimeSpan.Zero && motion == null && !HasLocalAnimationPreference())
            return;
        if (duration > TimeSpan.Zero && !HasLocalAnimationPreference())
            SetResourceReference(AnimationsAllowed, SystemParameters.ClientAreaAnimationKey);
        if (duration == TimeSpan.Zero || paper != null || !(bool)GetValue(AnimationsAllowed))
        {
            StopMotion();
            if (duration == TimeSpan.Zero && HasLocalAnimationPreference())
                ClearValue(AnimationsAllowed);
            return;
        }

        if (motion != null && motion.Duration != duration)
            StopMotion();
        motion ??= new Motion(this, duration);
    }

    private bool HasLocalAnimationPreference() => ReadLocalValue(AnimationsAllowed) != DependencyProperty.UnsetValue;

    private void StopMotion()
    {
        if (motion == null)
            return;
        motion.Stop();
        motion = null;
        foreach (var line in lines.Values)
            line.MotionOwner = null;
    }

    // Model edits can shift every index. Retain the drawing of each surviving
    // instance before refreshing, so an unrelated row never inherits its motion.
    private void ReconcileMotion()
    {
        if (motion == null || lines.Count == 0 || !animateNew)
            return;
        var retained = new Dictionary<int, Line>(lines.Count);
        Dictionary<string, int>? replacements = null;
        foreach (var (index, line) in lines)
        {
            var owner = line.MotionOwner;
            int next = owner == null ? index : projection.OwnerOf(owner);
            bool replaced = false;
            if (index < links.Count && ReferenceEquals(owner, links[index]) && projection.Owner(index) == index)
                next = index;
            if (next < 0 && owner?.Id is { } id && !Compatibility.IsBlank(id))
            {
                replacements ??= ReplacementIndices();
                if (replacements.TryGetValue(id, out var replacement) && replacement >= 0)
                {
                    next = replacement;
                    replaced = true;
                }
            }
            if (next >= 0 && next < links.Count && projection.Owner(next) == next &&
                (owner == null || ReferenceEquals(owner, links[next]) || replaced) &&
                retained.TryAdd(next, line))
            {
                orderDirty |= next != index;
                continue;
            }

            if (next < 0 && owner != null)
                motion.FadeOut(line);
            motion.Remove(line);
            orderDirty = true;
        }

        lines.Clear();
        foreach (var pair in retained)
            lines.Add(pair.Key, pair.Value);
        if (orderDirty)
        {
            paintOrder.Clear();
            paintOrder.AddRange(lines.Keys);
        }
    }

    private Dictionary<string, int> ReplacementIndices()
    {
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < links.Count; i++)
            if (links[i]?.Id is { } id && !Compatibility.IsBlank(id) && !ids.TryAdd(id, i))
                ids[id] = -1;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in lines.Values)
            if (line.MotionOwner?.Id is { } id && !Compatibility.IsBlank(id) && !seen.Add(id))
                ids[id] = -1;
        return ids;
    }

    private sealed partial class Line
    {
        internal Link? MotionOwner { get; set; }
        private double emphasis = 1;
        private double fade = 1;

        internal void Emphasize(double opacity)
        {
            emphasis = opacity;
            ApplyOpacity();
        }

        internal void Fade(double opacity)
        {
            fade = opacity;
            ApplyOpacity();
        }

        private void ApplyOpacity()
        {
            double opacity = emphasis * fade;
            if (Visual.Opacity != opacity)
                Visual.Opacity = opacity;
        }
    }

    private sealed class Motion(LinkAdorner owner, TimeSpan duration)
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private TimeSpan Now => owner.MotionClock?.Invoke() ?? clock.Elapsed;
        private readonly Dictionary<Line, Change> changes = [];
        private readonly List<Line> finished = [];
        private readonly List<Exit> exits = [];
        private bool listening;
        internal TimeSpan Duration => duration;

        private sealed class Change
        {
            internal TimeSpan? FadeStart;
            internal TimeSpan Started;
            internal LinkRoute? From;
            internal LinkRoute? Target;
        }

        private readonly record struct Exit(DrawingVisual Visual, double Opacity, TimeSpan Start);

        internal LinkRoute Update(Line line, Link link, LinkRoute route, bool created)
        {
            var previous = line.Route;
            bool replacement = line.MotionOwner != null && !ReferenceEquals(line.MotionOwner, link);
            line.MotionOwner = link;
            if (replacement && previous is { } original && original != route && !original.CanMorphTo(route))
            {
                FadeOut(line);
                created = true;
            }
            if (created)
            {
                line.Fade(.1);
                changes[line] = new Change { FadeStart = Now };
                Listen();
                return route;
            }

            changes.TryGetValue(line, out var change);
            if (change?.Target == route)
                return line.Route!.Value;

            if (change != null)
                change.Target = change.From = null;
            if (previous is not { } from || route == from || !from.CanMorphTo(route))
                return route;

            // Interpolate only the handles. A moving or recycled control always
            // gets its real endpoint positions in the same refresh.
            change ??= new Change();
            change.Started = Now;
            change.From = from;
            change.Target = route;
            changes[line] = change;
            Listen();
            return from;
        }

        internal void Remove(Line line)
        {
            changes.Remove(line);
            line.MotionOwner = null;
            line.Fade(1);
            DetachWhenIdle();
        }

        internal void FadeOut(Line line)
        {
            // The outgoing drawing has no entry in picking, selection or export.
            var visual = new DrawingVisual { Opacity = line.Visual.Opacity };
            using (var context = visual.RenderOpen())
                context.DrawDrawing(line.Visual.Drawing);
            owner.ports.Visual.Children.Insert(0, visual);
            exits.Add(new Exit(visual, visual.Opacity, Now));
            Listen();
        }

        private void Listen()
        {
            if (listening)
                return;
            listening = true;
            CompositionTarget.Rendering += Frame;
        }

        private void DetachWhenIdle()
        {
            if (!listening || changes.Count != 0 || exits.Count != 0)
                return;
            CompositionTarget.Rendering -= Frame;
            listening = false;
        }

        private void Frame(object? sender, EventArgs args) => Tick();

        internal void Tick()
        {
            if (owner.motion != this)
                return;
            owner.EnsureFresh();
            if (owner.motion == this)
                Advance(Now);
        }

        private double Ease(TimeSpan now, TimeSpan start)
        {
            double t = Compatibility.Clamp((now - start).TotalMilliseconds / duration.TotalMilliseconds, 0, 1);
            return t * t * (3 - 2 * t);
        }

        internal void Advance(TimeSpan now)
        {
            foreach (var (line, change) in changes)
            {
                if (change.FadeStart is { } fadeStart)
                {
                    double opacity = Ease(now, fadeStart);
                    line.Fade(.1 + .9 * opacity);
                    if (opacity == 1)
                        change.FadeStart = null;
                }
                if (change.Target is { } target)
                {
                    double t = Ease(now, change.Started);
                    line.Paint(t == 1 ? target : change.From!.Value.MorphTo(target, t));
                    owner.bridgesDirty = true;
                    if (t == 1)
                        change.Target = change.From = null;
                }
                if (change.FadeStart == null && change.Target == null)
                    finished.Add(line);
            }
            foreach (var line in finished)
                changes.Remove(line);
            finished.Clear();

            for (int i = exits.Count - 1; i >= 0; i--)
            {
                var exit = exits[i];
                double t = Ease(now, exit.Start);
                if (t < 1)
                    exit.Visual.Opacity = exit.Opacity * (1 - t);
                else
                {
                    owner.ports.Visual.Children.Remove(exit.Visual);
                    exits.RemoveAt(i);
                }
            }
            if (owner.bridgesDirty && !owner.retired)
            {
                owner.RefreshHandles();
                owner.ScheduleBridges();
            }
            DetachWhenIdle();
        }

        internal void Stop() => Advance(Now + duration);
    }
}

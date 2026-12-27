// SPDX-License-Identifier: MPL-2.0
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

public sealed partial class LinkAppearance
{
    /// <summary>Gets or sets the optional single-line caption.</summary>
    public string? Label { get; set; }
    /// <summary>Gets or sets the fraction of total path length measured from the source.</summary>
    public double LabelPosition { get; set; } = .5;
    /// <summary>Gets or sets the horizontal and vertical displacement in host coordinates.</summary>
    public Vector LabelOffset { get; set; }
    /// <summary>Gets or sets the maximum text width before an ellipsis is used.</summary>
    public double LabelMaxWidth { get; set; } = 144;
    /// <summary>Gets or sets whether to hide this label until the link is selected or previewed.</summary>
    public bool LabelOnlyWhenSelected { get; set; }
}

/// <summary>The displayed caption and its padded bounds in host coordinates.</summary>
/// <param name="Text">The single line after truncation.</param>
/// <param name="Bounds">The background rectangle.</param>
public readonly record struct LinkLabel(string Text, Rect Bounds);

public static partial class Links
{
    /// <summary>Returns the displayed label of a drawn connection, or null when the label is not displayed.</summary>
    public static LinkLabel? GetLabel(FrameworkElement host, Link link) => Session(host)?.LabelFor(link);
}

internal sealed partial class LinkAdorner
{
    internal LinkLabel? LabelFor(Link link)
    {
        EnsureFresh();
        return lines.GetValueOrDefault(projection.OwnerOf(link))?.Label;
    }

    private readonly record struct LabelStyle(string? Text, double Position, Vector Offset,
        double Width, double Dpi, Brush? Paper, Brush? Foreground)
    {
        internal static LabelStyle For(LinkAppearance? style, bool active, double dpi, Brush? paper, Brush? ink)
        {
            if (style?.Label == null || Compatibility.IsBlank(style.Label) || !active && style.LabelOnlyWhenSelected)
                return default;
            var ratio = Compatibility.IsFinite(style.LabelPosition)
                ? Compatibility.Clamp(style.LabelPosition, 0, 1) : .5;
            var shift = style.LabelOffset;
            if (!Compatibility.IsFinite(shift.X) || !Compatibility.IsFinite(shift.Y))
                shift = default;
            double width = Compatibility.IsFinite(style.LabelMaxWidth)
                ? Compatibility.Clamp(style.LabelMaxWidth, 16, 2000) : 144;
            return new(style.Label, ratio, shift, width, dpi, paper ?? Brushes.White, ink ?? Brushes.MidnightBlue);
        }
    }

    private sealed partial class Line
    {
        private LabelStyle labelStyle;
        private LabelText? caption;
        internal LinkLabel? Label { get; private set; }

        private void DrawCaption(DrawingContext drawing, LinkRoute route, LabelStyle style)
        {
            Label = null;
            if (style.Text == null)
            {
                caption = null;
                return;
            }
            caption ??= LabelText.Format(style.Text, style.Width, style.Dpi, style.Foreground!);
            var text = caption.Layout;
            var axis = measured ??= new MeasuredPath(route);
            var center = axis.At(axis.Length * style.Position).Point + style.Offset;
            var corner = center - new Vector(text.Width / 2, text.Height / 2);
            var bounds = Rect.Inflate(new Rect(corner, new Size(text.Width, text.Height)), 5, 2);
            Label = new LinkLabel(caption.Text, bounds);
            drawing.DrawRoundedRectangle(style.Paper, caption.Border, bounds, 4, 4);
            drawing.DrawText(text, corner);
        }
    }

    private sealed class LabelText(string text, FormattedText layout, Pen border)
    {
        private static readonly Typeface Typeface = new("Segoe UI");
        internal string Text { get; } = text;
        internal FormattedText Layout { get; } = layout;
        internal Pen Border { get; } = border;

        internal static LabelText Format(string source, double width, double dpi, Brush ink)
        {
            var display = source.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            var culture = CultureInfo.CurrentUICulture;
            var direction = culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            FormattedText Make(string value) =>
#if NETFRAMEWORK
                new(value, culture, direction, Typeface, 12, ink);
#else
                new(value, culture, direction, Typeface, 12, ink, dpi);
#endif
            var formatted = Make(display);
            if (formatted.Width > width)
            {
                var starts = StringInfo.ParseCombiningCharacters(display);
                int low = 0, high = starts.Length;
                while (low + 1 < high)
                {
                    int mid = low + (high - low) / 2;
                    if (Make(display.Substring(0, starts[mid]) + "…").Width <= width)
                        low = mid;
                    else
                        high = mid;
                }
                display = display.Substring(0, starts[low]) + "…";
                formatted = Make(display);
            }
            return new LabelText(display, formatted, new Pen(ink, .8));
        }
    }
}

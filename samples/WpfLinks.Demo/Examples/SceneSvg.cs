// SPDX-License-Identifier: MPL-2.0
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Xml;
using Microsoft.Win32;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static class SceneSvg
{
    private const string Svg = "http://www.w3.org/2000/svg";
    private static string Number(double n) => n.ToString("0.###", CultureInfo.InvariantCulture);

    internal static string Save(Window? owner, byte[] bytes)
    {
        var dialog = new SaveFileDialog { Filter = "Vector drawing (*.svg)|*.svg", FileName = "diagram.svg" };
        if (dialog.ShowDialog(owner) != true)
            return "Save cancelled.";
        try
        {
            File.WriteAllBytes(dialog.FileName, bytes);
            return $"Saved {bytes.Length:N0} bytes.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Could not write the file. Check the directory and its permissions.";
        }
    }

    internal static byte[] Render(LinkScene scene)
    {
        using var buffer = new MemoryStream();
        using var xml = XmlWriter.Create(buffer, new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", OmitXmlDeclaration = true
        });
        void Open(string name) => xml.WriteStartElement(name, Svg);
        void Attr(string name, string value) => xml.WriteAttributeString(name, value);
        void Set(string name, double value) => Attr(name, Number(value));
        Open("svg");
        Attr("viewBox", $"0 0 {Number(scene.Size.Width)} {Number(scene.Size.Height)}");
        Attr("overflow", "hidden");
        int serial = 0;
        foreach (var route in scene.Paths)
        {
            Color color = route.Color ?? Colors.SlateGray;
            string ink = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            string? clip = null;
            if (route.Clip is { } region)
            {
                clip = "clip" + (++serial).ToString(CultureInfo.InvariantCulture);
                Open("clipPath");
                Attr("id", clip);
                Open("path");
                Attr("clip-rule", "evenodd");
                Attr("d", Data(region.GetOutlinedPathGeometry()));
                xml.WriteEndElement();
                xml.WriteEndElement();
            }
            Open("g");
            if (clip != null)
                Attr("clip-path", $"url(#{clip})");
            Set("opacity", route.Opacity * color.A / 255);
            Open("path");
            Attr("d", Data(route.Stroke));
            Attr("fill", "none");
            Attr("stroke", ink);
            Set("stroke-width", route.Thickness);
            Attr("stroke-linecap", route.StartMarker == null && route.EndMarker == null ? "round" : "butt");
            if (route.Dashed)
                Attr("stroke-dasharray", $"{Number(2 * route.Thickness)} {Number(2 * route.Thickness)}");
            xml.WriteEndElement();
            foreach (var marker in new[] { route.StartMarker, route.EndMarker })
            {
                if (marker == null)
                    continue;
                Open("path");
                Attr("d", Data(marker));
                Attr("fill", ink);
                Attr("fill-rule", "evenodd");
                xml.WriteEndElement();
            }
            if (route.Continuation is { } end)
            {
                Open("circle");
                Set("cx", end.X);
                Set("cy", end.Y);
                Set("r", 4);
                Attr("fill", "white");
                Attr("stroke", ink);
                Set("stroke-width", route.Thickness);
                xml.WriteEndElement();
            }
            if (route.Label is { } label)
            {
                var bounds = label.Bounds;
                Open("rect");
                Set("x", bounds.X);
                Set("y", bounds.Y);
                Set("width", bounds.Width);
                Set("height", bounds.Height);
                Set("rx", 4);
                Attr("fill", "white");
                Attr("stroke", ink);
                xml.WriteEndElement();
                Open("text");
                Set("x", bounds.X + bounds.Width / 2);
                Set("y", bounds.Y + bounds.Height / 2 + 4);
                Attr("text-anchor", "middle");
                Attr("font-family", "Segoe UI, sans-serif");
                Attr("font-size", "12");
                Attr("fill", "#18334F");
                xml.WriteString(SafeText(label.Text));
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.Flush();
        return buffer.ToArray();
    }

    private static string SafeText(string text)
    {
        var result = new StringBuilder();
        foreach (var rune in text.EnumerateRunes())
            if (!rune.IsBmp || XmlConvert.IsXmlChar((char)rune.Value))
                result.Append(rune.ToString());
        return result.ToString();
    }

    private static string Data(Geometry geometry)
    {
        var path = PathGeometry.CreateFromGeometry(geometry);
        var data = new StringBuilder();
        void Append(Point pt)
        {
            pt = path.Transform?.Transform(pt) ?? pt;
            data.Append(' ').Append(Number(pt.X)).Append(' ').Append(Number(pt.Y));
        }
        foreach (var figure in path.Figures)
        {
            data.Append('M');
            Append(figure.StartPoint);
            foreach (var segment in figure.Segments)
            {
                switch (segment)
                {
                    case LineSegment line:
                        data.Append('L');
                        Append(line.Point);
                        break;
                    case BezierSegment curve:
                        data.Append('C');
                        Append(curve.Point1);
                        Append(curve.Point2);
                        Append(curve.Point3);
                        break;
                    case QuadraticBezierSegment quadratic:
                        data.Append('Q');
                        Append(quadratic.Point1);
                        Append(quadratic.Point2);
                        break;
                    case PolyLineSegment lines:
                        data.Append('L');
                        foreach (var point in lines.Points)
                            Append(point);
                        break;
                    case PolyBezierSegment curves:
                        data.Append('C');
                        foreach (var point in curves.Points)
                            Append(point);
                        break;
                    case PolyQuadraticBezierSegment quadratics:
                        data.Append('Q');
                        foreach (var point in quadratics.Points)
                            Append(point);
                        break;
                    default:
                        throw new NotSupportedException("The scene contains an unknown segment type.");
                }
            }
            if (figure.IsClosed)
                data.Append('Z');
        }
        return data.ToString();
    }
}

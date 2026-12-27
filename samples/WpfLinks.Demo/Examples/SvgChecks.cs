// SPDX-License-Identifier: MPL-2.0
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckSvg(GalleryWindow gallery)
    {
        var page = await Page<SvgPage>(gallery, "svg");
        XNamespace svg = "http://www.w3.org/2000/svg";
        XDocument FileContents(int paths, int captions)
        {
            var bytes = page.Capture();
            var text = Encoding.UTF8.GetString(bytes);
            var xml = XDocument.Parse(text);
            Require(xml.Root?.Name == svg + "svg" && xml.Descendants(svg + "g").Count() == paths &&
                xml.Descendants(svg + "text").Count() == captions &&
                xml.Descendants(svg + "path").All(p => p.Attribute("d")?.Value.StartsWith('M') == true),
                "SVG path, content or namespace mismatch.");
            foreach (var forbidden in new[] { "redacted", "internal", "Studio control", "Local notes", "Private monitor",
                "Distribution", "absent", "script", "href" })
                Require(!text.Contains(forbidden, StringComparison.OrdinalIgnoreCase), "Private text reached SVG.");
            Require(page.Capture().SequenceEqual(bytes), "SVG is not deterministic.");
            return xml;
        }
        var original = FileContents(2, 0);
        Require(original.Descendants(svg + "path").Any(p => p.Attribute("stroke-dasharray") != null) &&
            original.Descendants(svg + "path").Count(p => p.Attribute("fill-rule") != null) == 2,
            "The SVG omitted markers or dash style.");
        page.Allow.IsChecked = true;
        Click(page.Preview);
        Require(FileContents(2, 1).Descendants(svg + "text").Single().Value == "Mix & send",
            "The allowed caption was not escaped correctly.");
        page.Hide.IsChecked = true;
        await Idle();
        FileContents(1, 0);
        var snapshot = LinkScene.Capture(page.Host);
        var saved = CultureInfo.CurrentCulture;
        try
        {
            var plain = SceneSvg.Render(snapshot);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Require(plain.SequenceEqual(SceneSvg.Render(snapshot)), "Culture changed SVG coordinates.");
        }
        finally { CultureInfo.CurrentCulture = saved; }
    }
}

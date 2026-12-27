// SPDX-License-Identifier: MPL-2.0
using System.IO;
using System.Xml;
using WpfLinks.Check;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckXaml(GalleryWindow gallery)
    {
        var page = await Page<XamlPage>(gallery, "xaml");
        Require(page.Findings.Select(f => f.Code).Order().SequenceEqual(["WL001", "WL002", "WL003"]) &&
            page.Findings.All(f => f.Line > 1 && f.Column > 0), "Expected three source locations in the malformed fixture.");
        page.Issues.SelectedIndex = 0;
        Require(page.SourceText.SelectedText.Contains("ConnectExtension"), "Jump to source selected the wrong line.");
        string original = page.SourceText.Text;
        Click(page.Repaired);
        Require(page.Findings.Count == 0, "The repaired XAML has a false warning.");
        Click(page.Bound);
        Require(page.Findings.Count == 0, "Bindings, separate scopes or repeated templates caused a warning.");
        page.SourceText.Text = original.Replace("DataType=\"video\"", "DataType=\"{Binding Kind}\"");
        Click(page.Inspect);
        Require(page.Findings.Count == 2 && page.Findings.All(x => x.Code != "WL002"), "A dynamic type was compared.");
        page.SourceText.Text = "<Grid>";
        Click(page.Inspect);
        Require(page.Status.Text.StartsWith("Cannot read XML"), "Malformed XML was accepted.");
        foreach (var input in new[] { "<!DOCTYPE Grid><Grid/>", "<Grid>" + new string('a', XamlInspector.Limit) + "</Grid>" })
        {
            try
            {
                XamlInspector.Inspect(new StringReader(input));
                throw new InvalidOperationException("An unsafe or oversized XML document was accepted.");
            }
            catch (XmlException) { }
        }
        Click(page.Bad);
    }
}

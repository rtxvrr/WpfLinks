// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckDiagnostics(GalleryWindow gallery)
    {
        var page = await Page<DiagnosticsPage>(gallery, "diagnostics");
        var link = Links.GetConnections(page.Desk)!.Single();
        Require(link.SourcePort == "out" && link.TargetPort == "in", "XAML lost the saved ports.");
        void Expect(params string[] codes) =>
            Require(page.Findings.Select(x => x.Code).Order().SequenceEqual(codes), "Unexpected live diagnostics.");
        Expect("WL001", "WL002", "WL003");
        Click(page.Rename);
        Expect("WL002", "WL003");
        Click(page.Match);
        Expect("WL003");
        Click(page.Attach);
        Expect();
        Require(ReferenceEquals(link, Links.GetConnections(page.Desk)!.Single()) && Links.GetPath(page.Desk, link) != null,
            "A repair replaced the model record or removed its path.");
        Click(page.Reset);
        Expect("WL001", "WL002", "WL003");
    }
}

// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class DiagnosticsPage : UserControl
{
    internal IReadOnlyList<LinkIssue> Findings { get; private set; } = [];

    public DiagnosticsPage()
    {
        InitializeComponent();
        Links.SetValidator(Desk, _ => LinkValidation.Reject("fixture", "Use the repair buttons to change the declaration."));
        Links.SetStyleResolver(Desk, _ => Findings.Any(f => f.Code == "WL002")
            ? new LinkAppearance { Dashed = true, Stroke = Brushes.Firebrick, Label = "Mismatch" } : null);
        Loaded += Scan;
    }

    private void Scan(object sender, RoutedEventArgs e)
    {
        Findings = LinkDiagnostics.Inspect(Fixture);
        Status.Text = Findings.Count == 0 ? "No remaining issues" : $"Configuration issues   ·   {Findings.Count}";
        Issues.Text = string.Join(Environment.NewLine, Findings.Select(i => $"{i.Code}   {i.Message}"));
        Links.InvalidateStyle(Desk);
    }

    private void FixDuplicate(object sender, RoutedEventArgs e)
    {
        Links.SetId(Second, "Backup");
        SecondId.Text = "ID · Backup";
        Rename.IsEnabled = false;
        Scan(sender, e);
    }

    private void FixTypes(object sender, RoutedEventArgs e)
    {
        SetType("audio");
        Match.IsEnabled = false;
        Scan(sender, e);
    }

    private void SetType(string type)
    {
        var ports = (PortCollection)Links.GetPorts(Receiver)!.Clone();
        ports[0].DataType = type;
        Links.SetPorts(Receiver, ports);
        Kind.Text = "Monitor   ·   " + type;
    }

    private void FixHost(object sender, RoutedEventArgs e)
    {
        Links.SetConnections(Auxiliary, []);
        OwnerState.Text = "Host · Auxiliary";
        Attach.IsEnabled = false;
        Scan(sender, e);
    }

    private void ResetIssues(object sender, RoutedEventArgs e)
    {
        Links.SetId(Second, "Deck");
        SecondId.Text = "ID · Deck";
        SetType("video");
        Links.SetConnections(Auxiliary, null);
        OwnerState.Text = "No host";
        Rename.IsEnabled = Match.IsEnabled = Attach.IsEnabled = true;
        Scan(sender, e);
    }
}

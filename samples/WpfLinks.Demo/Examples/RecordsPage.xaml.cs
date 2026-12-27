// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WpfLinks.Demo;

public partial class RecordsPage : UserControl, IDisposable
{
    private static readonly Dictionary<string, string> Renamed = new() { ["legacy-monitor"] = "screen" };
    private static ObservableCollection<Patch> Example(string monitor = "screen") =>
    [
        new("A-01", "camera", "send", monitor, "receive", true),
        new("A-02", "desk", "send", "disk", "receive", false),
        new("A-03", "deck", "send", "stream", "receive", true)
    ];

    internal LinkSource<Patch> Routes { get; } = new(Example(), PatchFile.ToLink, PatchFile.FromLink);

    public RecordsPage()
    {
        InitializeComponent();
        DataContext = Routes;
        Links.SetPortRules(Host, (_, port) => new PortRule(port == "send" ? PortDirection.Output : PortDirection.Input));
        Links.SetConnectionFilter(Host, l => l.SourcePort == "send" && l.TargetPort == "receive");
        Links.SetNewLinkId(Host, () => Guid.NewGuid().ToString("N"));
        Rows.SelectedIndex = 0;
        Routes.CollectionChanged += Changed;
        Describe();
    }

    private void Changed(object? sender, NotifyCollectionChangedEventArgs e) => Describe();

    private void Describe(string message = "")
    {
        int missing = Routes.Count(l => l.Source is not ("camera" or "deck" or "desk") ||
            l.Target is not ("screen" or "stream" or "disk") || l.SourcePort != "send" ||
            l.TargetPort != "receive" || l.Target == "screen" && Missing.IsChecked == true);
        Notice.Text = $"{message}{Routes.Count} records  ·  {Routes.Records.Count(p => p.Live)} live  ·  " +
            $"{missing} waiting for an endpoint or port";
    }

    internal void LoadBytes(byte[] bytes)
    {
        var next = PatchFile.Decode(bytes, Renamed, out int migrated);
        Links.CancelEdit(Host);
        Routes.ReplaceSource(next);
        Rows.SelectedIndex = 0;
        Describe($"Loaded v1  ·  {migrated} renamed endpoints  ·  ");
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "Patch file (*.json)|*.json", FileName = "links.json" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;
        TryFile(() =>
        {
            PatchFile.Save(dialog.FileName, Routes.Records);
            Describe("Saved v1  ·  ");
        });
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Patch file (*.json)|*.json" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            TryFile(() => LoadBytes(PatchFile.Read(dialog.FileName)));
    }

    private void TryFile(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            Notice.Text = ex is JsonException ? "Invalid patch document. No records changed." : ex.Message;
        }
    }

    private void Legacy_Click(object sender, RoutedEventArgs e) =>
        LoadBytes(PatchFile.Encode(Example("legacy-monitor")));

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        Missing.IsChecked = false;
        Routes.ReplaceSource(Example());
        Rows.SelectedIndex = 0;
    }

    private void AvailabilityChanged(object sender, RoutedEventArgs e)
    {
        bool missing = Missing.IsChecked == true;
        Links.SetPorts(Screen, missing ? [] : (PortCollection)Resources["Receive"]);
        Screen.IsEnabled = !missing;
        Screen.Opacity = missing ? .55 : 1;
        Describe();
    }

    private void Delete_Click(object sender, RoutedEventArgs e) => Links.DeleteSelected(Host);
    private void Replace_Click(object sender, RoutedEventArgs e) => ChangeRecord(true);
    private void Live_Click(object sender, RoutedEventArgs e) => ChangeRecord(false);

    internal void ChangeRecord(bool replace)
    {
        if (Rows.SelectedItem is not Link selected)
        {
            Notice.Text = "Select a line or a record first.";
            return;
        }
        int index = Routes.IndexOf(selected);
        var patch = Routes.Records[index];
        if (replace)
            Routes.Records[index] = new Patch(patch.Key, patch.From, patch.Socket,
                patch.Destination == "disk" ? "stream" : "disk", "receive", patch.Live);
        else
            patch.Live = !patch.Live;
        Rows.SelectedItem = Routes[index];
    }

    public void Dispose()
    {
        Routes.CollectionChanged -= Changed;
        Routes.Dispose();
    }
}

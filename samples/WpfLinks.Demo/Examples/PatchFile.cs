// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace WpfLinks.Demo;

// Application records do not depend on Link or any WPF control.
internal sealed class Patch(string key, string from, string socket, string destination, string input, bool live)
    : INotifyPropertyChanged
{
    public string Key { get; } = key;
    public string From { get; } = from;
    public string Socket { get; } = socket;
    public string Destination { get; } = destination;
    public string Input { get; } = input;
    public bool Live
    {
        get => field;
        set
        {
            if (field == value)
                return;
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Live)));
        }
    } = live;
    public event PropertyChangedEventHandler? PropertyChanged;
}

internal static class PatchFile
{
    private sealed record FileModel(int Version, Route[] Routes);
    private sealed record Route(string Id, string From, string Socket, string To, string Input, string Style);
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false, MaxDepth = 8
    };

    internal static Link ToLink(Patch patch) => new Link(patch.From, patch.Destination)
        .WithId(patch.Key).WithPorts(patch.Socket, patch.Input)
        .WithStyle(patch.Live ? Colors.Teal : null, null, null);

    internal static Patch FromLink(Link link, Patch? existing) =>
        new(link.Id!, link.Source, link.SourcePort!, link.Target, link.TargetPort!, link.Color == Colors.Teal);

    internal static byte[] Encode(IEnumerable<Patch> records)
    {
        var routes = records.Select(p => new Route(p.Key, p.From, p.Socket, p.Destination, p.Input,
            p.Live ? "live" : "pending")).ToArray();
        return JsonSerializer.SerializeToUtf8Bytes(new FileModel(1, routes), Options);
    }

    internal static ObservableCollection<Patch> Decode(ReadOnlySpan<byte> bytes,
        IReadOnlyDictionary<string, string> renamed, out int migrated)
    {
        if (bytes.Length > 4 * 1024 * 1024)
            throw new InvalidDataException("Choose a patch file smaller than 4 MiB.");
        var doc = JsonSerializer.Deserialize<FileModel>(bytes, Options);
        if (doc?.Version != 1 || doc.Routes == null || doc.Routes.Length > 10000)
            throw new InvalidDataException("Expected version 1 and at most 10,000 routes.");
        var items = new ObservableCollection<Patch>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        int changes = 0;
        string Resolve(string name)
        {
            if (!renamed.TryGetValue(name, out var replacement))
                return name;
            changes++;
            return replacement;
        }
        foreach (var route in doc.Routes)
        {
            if (route == null || new[] { route.Id, route.From, route.Socket, route.To, route.Input }
                .Any(v => string.IsNullOrWhiteSpace(v) || v.Length > 128 || v.Any(char.IsControl)) ||
                !ids.Add(route.Id) || route.Style is not ("live" or "pending"))
                throw new InvalidDataException("Check the IDs, ports and style keys. Each route needs a unique ID.");
            var from = Resolve(route.From);
            var to = Resolve(route.To);
            if (from == to)
                throw new InvalidDataException("The same endpoint occurs at both ends of a route.");
            items.Add(new Patch(route.Id, from, route.Socket, to, route.Input, route.Style == "live"));
        }
        migrated = changes;
        return items;
    }

    internal static void Save(string path, IEnumerable<Patch> records)
    {
        var bytes = Encode(records);
        // Validate the entire document before replacing an existing file.
        _ = Decode(bytes, new Dictionary<string, string>(), out _);
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var temp = Path.Combine(directory, Path.GetRandomFileName());
        var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
                stream.Write(bytes);
            File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
    }

    internal static byte[] Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 4 * 1024 * 1024)
            throw new InvalidDataException("Choose a patch file smaller than 4 MiB.");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
}

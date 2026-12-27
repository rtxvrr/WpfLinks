// SPDX-License-Identifier: MPL-2.0
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace WpfLinks.Check;

internal sealed record Finding(string Code, int Line, int Column, string Message);

// Treat markup as XML data. Resolving a binding or creating a control would execute application code.
internal static class XamlInspector
{
    internal const int Limit = 1024 * 1024;
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace Links = "clr-namespace:WpfLinks;assembly=WpfLinks";
    private static readonly XNamespace Extensions = "clr-namespace:WpfLinks.Experimental;assembly=WpfLinks";

    private sealed class Host
    {
        internal readonly Dictionary<string, XElement?> Endpoints = new(StringComparer.Ordinal);
        internal readonly Dictionary<(string Id, string Port), string?> Types = [];
        internal readonly List<XElement> Connections = [];
    }

    internal static IReadOnlyList<Finding> Inspect(TextReader source)
    {
        using var reader = XmlReader.Create(source, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = Limit
        });
        var root = XElement.Load(reader, LoadOptions.SetLineInfo);
        var issues = new List<Finding>();
        var hosts = new List<Host>();
        Visit(root, null, 0);
        foreach (var host in hosts)
            CheckTypes(host);
        return issues.OrderBy(i => i.Line).ThenBy(i => i.Column).ToArray();

        void Visit(XElement element, Host? host, int depth)
        {
            if (depth > 128)
                throw new XmlException("The view exceeds 128 nesting levels.");
            var name = element.Name;
            if (name.LocalName.Contains('.') || name.Namespace == Wpf &&
                name.LocalName is "DataTemplate" or "HierarchicalDataTemplate" or "ControlTemplate" or
                    "ItemsPanelTemplate" or "ResourceDictionary" or "Style" or "FrameworkTemplate")
                return;
            var declaration = element.Element(Links + "Links.Connections");
            if (element.Attribute(Links + "Links.Connections") != null || declaration != null)
            {
                host = new Host();
                hosts.Add(host);
                if (declaration?.Element(Extensions + "ConnectionList") is { } list &&
                    element.Attribute(Links + "Links.PortRules") == null &&
                    element.Element(Links + "Links.PortRules") == null)
                    host.Connections.AddRange(list.Elements().Where(e => e.Name.Namespace == Extensions &&
                        e.Name.LocalName is "Connect" or "ConnectExtension"));
            }
            else if (Literal(element, Links + "Links.Id") is { } id)
            {
                if (host == null)
                    Add(element, "WL003", $"'{id}' has no declared host. Set Links.Connections on an ancestor.");
                else if (!host.Endpoints.TryAdd(id, element))
                {
                    if (host.Endpoints[id] != null)
                        Add(element, "WL001", $"'{id}' duplicates line {Line(host.Endpoints[id]!)}. Rename one endpoint.");
                    host.Endpoints[id] = null;
                }
                else if (element.Element(Links + "Links.Ports")?.Element(Links + "PortCollection") is { } collection)
                {
                    foreach (var port in collection.Elements(Links + "Port"))
                    {
                        if (Literal(port, "Id") is not { } key)
                            continue;
                        if (!host.Types.TryAdd((id, key), Literal(port, "DataType")))
                        {
                            Add(port, "WL004", $"'{id}' repeats '{key}'. Rename one port.");
                            host.Types[(id, key)] = null;
                        }
                    }
                }
            }
            foreach (var child in element.Elements())
                Visit(child, host, depth + 1);
        }

        void CheckTypes(Host host)
        {
            foreach (var connection in host.Connections)
            {
                var a = Literal(connection, "Source");
                var b = Literal(connection, "Target");
                var from = Literal(connection, "SourcePort");
                var to = Literal(connection, "TargetPort");
                if (a == null || b == null || from == null || to == null ||
                    host.Endpoints.GetValueOrDefault(a) == null || host.Endpoints.GetValueOrDefault(b) == null)
                    continue;
                var first = host.Types.GetValueOrDefault((a, from));
                var second = host.Types.GetValueOrDefault((b, to));
                if (first != null && second != null && first != second)
                    Add(connection, "WL002", $"'{a}.{from}' ({first}) cannot match '{b}.{to}' ({second}). " +
                        "Choose ports of the same type.");
            }
        }

        void Add(XElement element, string code, string message) =>
            issues.Add(new Finding(code, Line(element), ((IXmlLineInfo)element).LinePosition, message));
    }

    private static int Line(XElement element) => ((IXmlLineInfo)element).LineNumber;

    private static string? Literal(XElement element, XName name)
    {
        string? value = element.Attribute(name)?.Value.Trim();
        return string.IsNullOrEmpty(value) || value.StartsWith('{') ? null : value;
    }
}

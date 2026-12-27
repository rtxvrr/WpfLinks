// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Theory]
    [InlineData("ListBox")]
    [InlineData("ListView")]
    [InlineData("DataGrid")]
    [InlineData("ItemsControl")]
    [InlineData("VirtualItemsControl")]
    public Task ItemLayoutTracksCurrentViewOrderAndRecycledIds(string kind) => WithWindow(decorator =>
    {
        var template = (DataTemplate)XamlReader.Parse("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          xmlns:wl="clr-namespace:WpfLinks;assembly=WpfLinks">
                <Border Height="28" wl:Links.Id="{Binding}" />
            </DataTemplate>
            """);
        var data = new ObservableCollection<string>(Enumerable.Range(0, 400).Select(i => $"item-{i:000}"));
        var items = new ListCollectionView(data);
        var control = kind switch
        {
            "ListBox" => new ListBox(),
            "ListView" => new ListView(),
            "DataGrid" => new DataGrid
            {
                AutoGenerateColumns = false, CanUserAddRows = false, EnableRowVirtualization = true,
                Columns = { new DataGridTemplateColumn { Width = 100, CellTemplate = template } }
            },
            _ => new ItemsControl()
        };
        if (kind == "VirtualItemsControl")
        {
            control.Template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                 TargetType="ItemsControl">
                    <ScrollViewer CanContentScroll="True"><ItemsPresenter /></ScrollViewer>
                </ControlTemplate>
                """);
            control.ItemsPanel = (ItemsPanelTemplate)XamlReader.Parse("""
                <ItemsPanelTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                    <VirtualizingStackPanel />
                </ItemsPanelTemplate>
                """);
        }
        control.ItemsSource = items;
        control.ItemTemplate = template;
        VirtualizingPanel.SetIsVirtualizing(control, true);
        VirtualizingPanel.SetVirtualizationMode(control, VirtualizationMode.Recycling);
        if (control is ListBox list)
            list.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        var panel = new Grid { ColumnDefinitions = { new(), new() } };
        var first = new Border { Height = 30 };
        Links.SetId(first, "source");
        panel.Children.Add(first);
        FrameworkElement scroll = kind == "ItemsControl" ? new ScrollViewer { Content = control } : control;
        Grid.SetColumn(scroll, 1);
        panel.Children.Add(scroll);
        var link = new Link("source", "item-000");
        Links.SetConnections(panel, [link]);
        Links.SetShowOffscreenLinks(panel, true);
        using var layout = new ItemLinkLayout(panel);
        layout.Add<string>(control, id => id, Dock.Left, additionalPorts: ["summary"]);
        decorator.Child = panel;
        DrainDispatcher();
        Assert.Equal(LinkStatus.Visible, Links.GetStatus(panel, link));
        if (kind != "ItemsControl")
        {
            Assert.True(layout.Locate("item-399", null)?.Position.Y > panel.ActualHeight / 2);
            Assert.Equal(layout.Locate("item-399", null), layout.Locate("item-399", "summary"));
        }
        Assert.True(layout.Reveal("item-399"));
        DrainDispatcher();
        Assert.Equal(LinkStatus.Continuation, Links.GetStatus(panel, link));
        Assert.False(layout.Reveal("item-000", "unknown"));
        Assert.True(layout.Reveal("item-000"));
        DrainDispatcher();
        Assert.Equal(LinkStatus.Visible, Links.GetStatus(panel, link));

        data.Add("item-000");
        DrainDispatcher();
        Assert.Equal(LinkStatus.DuplicateId, Links.GetStatus(panel, link));
        Assert.False(layout.Reveal("item-000"));
        Assert.Null(layout.Locate("item-000", null));
        int matches = 0;
        items.Filter = item => (string)item != "item-000" || ++matches == 1;
        DrainDispatcher();
        Assert.True(layout.Reveal("item-000"));
        DrainDispatcher();
        Assert.Equal(LinkStatus.Visible, Links.GetStatus(panel, link));
        items.Filter = item => (string)item != "item-000";
        DrainDispatcher();
        Assert.False(layout.Reveal("item-000"));
        Assert.Equal(LinkStatus.Unrealized, Links.GetStatus(panel, link));

        decorator.Child = null;
        DrainDispatcher();
        Assert.False(layout.Reveal("item-399"));
        data.Remove("item-399");
        decorator.Child = panel;
        DrainDispatcher();
        Assert.False(layout.Reveal("item-399"));
        layout.Dispose();
        Assert.Null(Links.GetVirtualLayout(panel));
        Assert.Throws<ObjectDisposedException>(() => layout.Reveal("item-001"));
    });

    [Fact]
    public Task ItemLayoutExpandsTreeParentsAndFindsTheOriginalHeader() => WithWindow(decorator =>
    {
        var tree = new TreeView { Width = 150, HorizontalAlignment = HorizontalAlignment.Right };
        TreeViewItem Node(string id)
        {
            var header = new TextBlock { Text = id, Padding = new Thickness(5) };
            Links.SetId(header, id);
            var node = new TreeViewItem { Header = header, Tag = id };
            Links.SetIsExpanded(header, false);
            node.Expanded += (_, args) =>
            {
                if (ReferenceEquals(args.OriginalSource, node))
                    Links.SetIsExpanded(header, true);
            };
            return node;
        }
        var root = Node("root");
        var child = Node("child");
        var leaf = Node("leaf");
        root.Items.Add(child);
        child.Items.Add(leaf);
        tree.Items.Add(root);
        var nodes = new[] { root, child, leaf }.ToDictionary(node => (string)node.Tag);
        var source = new Border { Width = 50, Height = 30, HorizontalAlignment = HorizontalAlignment.Left };
        Links.SetId(source, "source");
        var host = new Grid { Children = { source, tree } };
        var link = new Link("source", "leaf");
        Links.SetParents(host, [new("leaf", "child"), new("child", "root")]);
        Links.SetConnections(host, [link]);
        using var layout = new ItemLinkLayout(host);
        layout.Add<TreeViewItem>(tree, node => (string)node.Tag, Dock.Left,
            isCollapsed: id => !nodes[id].IsExpanded, expand: id => nodes[id].IsExpanded = true,
            children: node => node.Items.Cast<TreeViewItem>());
        decorator.Child = host;
        DrainDispatcher();
        Assert.Equal(LinkStatus.Visible, Links.GetStatus(host, link));
        var projected = Links.GetPath(host, link)!.Bounds;
        Assert.True(layout.Reveal("leaf"));
        DrainDispatcher();
        Assert.True(root.IsExpanded && child.IsExpanded);
        Assert.Equal(LinkStatus.Visible, Links.GetStatus(host, link));
        Assert.NotEqual(projected, Links.GetPath(host, link)!.Bounds);
        Assert.False(tree.IsKeyboardFocusWithin);
        child.Items.Remove(leaf);
        layout.Refresh();
        DrainDispatcher();
        Assert.False(layout.Reveal("leaf"));
        child.Items.Add(leaf);
        layout.Refresh();
        Assert.True(layout.Reveal("leaf"));
        DrainDispatcher();
        Assert.Equal(LinkStatus.Visible, Links.GetStatus(host, link));
        Links.GetParents(host)!.Add(new("root", "leaf"));
        Assert.False(layout.Reveal("leaf"));
        Assert.False(layout.Reveal(new Link("missing", "leaf")));
    });
}

// SPDX-License-Identifier: MPL-2.0
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task KeyboardEditsRecheckVisibleTargetsAndKeepMouseSettings() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new Border { Width = 40, Height = 40 }, "a", 10, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "b", 230, 20);
        var target = new Border { Width = 40, Height = 40 };
        Place(host, target, "c", 230, 150);
        Links.SetConnections(host, [new Link("a", "b")]);
        int validated = 0;
        Links.SetValidator(host, _ => { ++validated; return LinkValidation.Allowed; });
        Links.SetPortRules(host, (id, _) => new PortRule(id == "a" ? PortDirection.Output : PortDirection.Input));
        decorator.Child = host;
        var layer = GetAdorner(host);
        Assert.Equal(new LinkAddress("a"), Assert.Single(Links.GetKeyboardChoices(host)));
        Assert.False(Links.BeginKeyboardEdit(host, new("b")));
        Assert.True(Links.BeginKeyboardEdit(host, new("a")));
        Assert.False(Links.GetTwoStep(host));
        Assert.False(host.IsMouseCaptured);
        Assert.Equal(new LinkAddress("c"), Assert.Single(Links.GetKeyboardChoices(host)));
        Assert.True(Links.PreviewKeyboardTarget(host, new("c")));
        layer.Refresh();
        Assert.NotNull(layer.PreviewRoute);
        Assert.Equal(0, validated);
        Links.SetId(target, "new");
        Assert.False(Links.ConfirmKeyboardEdit(host, new("c")));
        Assert.False(Links.IsKeyboardEditing(host));
        Assert.Equal("missing-target", Links.GetLastResult(host)?.Code);
        Assert.True(Links.BeginKeyboardEdit(host, new("a")));
        Assert.True(Links.ConfirmKeyboardEdit(host, new("new")));
        Assert.False(Links.ConfirmKeyboardEdit(host, new("new")));
        Assert.Equal(1, validated);
        layer.Refresh();
        Assert.Null(layer.PreviewRoute);
    });
}

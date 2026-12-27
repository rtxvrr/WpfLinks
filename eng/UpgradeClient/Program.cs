// SPDX-License-Identifier: MPL-2.0
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using System.Windows.Media;
using WpfLinks;

public sealed class Model
{
    public Model() { Connections = new ObservableCollection<Link>(); }
    public ObservableCollection<Link> Connections { get; private set; }
    public Link Selected { get; set; }
}

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var reference = Assembly.GetExecutingAssembly().GetReferencedAssemblies().Single(a => a.Name == "WpfLinks");
        var loaded = typeof(Link).Assembly.GetName();
        Check(reference.Version == new Version(0, 2, 0, 0), "Expected the original client reference.");
        Check(loaded.Version == new Version(args[0]), "Unexpected WpfLinks runtime assembly.");

        var app = new Application();
#if NET35
        Grid view;
        using (var stream = typeof(Program).Assembly.GetManifestResourceStream("UpgradeClient.View.xaml"))
            view = (Grid)System.Windows.Markup.XamlReader.Load(stream);
#else
        var view = (Grid)Application.LoadComponent(new Uri("/UpgradeClient;component/View.xaml", UriKind.Relative));
#endif
        var model = new Model();
        var link = new Link("source", "target").WithPorts("out", "in").WithId("route");
        model.Connections.Add(link);
        model.Selected = link;
        view.DataContext = model;
        var window = new Window
        {
            Content = view, Width = 400, Height = 200, WindowStyle = WindowStyle.None,
            ShowActivated = false, ShowInTaskbar = false, Left = -10000, Top = -10000, Opacity = 0
        };
        try
        {
            window.Show();
            Drain();
            var source = Links.GetPorts(view.Children[0]).Single();
            var target = Links.GetPorts(view.Children[1]).Single();
            Check(source.Id == "out" && source.Side == Dock.Right && target.Id == "in" && target.Side == Dock.Left,
                "The named ports did not load from XAML.");
            Check(ReferenceEquals(Links.GetConnections(view), model.Connections) &&
                ReferenceEquals(Links.GetSelectedLink(view), link), "The initial bindings failed.");
            Check(ReferenceEquals(Links.HitTest(view, new Point(160, 70)), link), "The route could not be picked.");
            Check(Links.DeleteSelected(view), "The selected record could not be deleted.");
            Drain();
            Check(model.Connections.Count == 0 && model.Selected == null &&
                BindingOperations.IsDataBound(view, Links.SelectedLinkProperty), "The two-way binding was lost.");
            var next = link.WithStyle(Colors.Blue, 3, LinkShape.Straight);
            Check(Links.Create(view, next).IsAllowed, "Creating a replacement failed.");
            Drain();
            Check(ReferenceEquals(model.Connections.Single(), next) && Links.GetPath(view, next).IsFrozen,
                "The new collection entry did not draw.");
        }
        finally
        {
            window.Close();
            app.Shutdown();
        }
        Console.WriteLine("CLR " + Environment.Version + ", reference " + reference.Version + ", loaded " + loaded.Version);
    }

    private static void Drain()
    {
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
    }

    private static void Check(bool success, string message)
    {
        if (!success)
            throw new InvalidOperationException(message);
    }
}

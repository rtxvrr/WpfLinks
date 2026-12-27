// SPDX-License-Identifier: MPL-2.0
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using WpfLinks;

public sealed class Model
{
    public ObservableCollection<Link> Connections { get; } = new ObservableCollection<Link>();
    public Link Selected { get; set; }
}

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
            var app = new Application();
#if NET35
            using var stream = typeof(Program).Assembly.GetManifestResourceStream("PackageConsumer.View.xaml");
            var view = (Grid)System.Windows.Markup.XamlReader.Load(stream);
#else
            var view = (Grid)Application.LoadComponent(new Uri("/PackageConsumer;component/View.xaml", UriKind.Relative));
#endif
            var model = new Model();
            var link = new Link("source", "target") { SourcePort = "out", TargetPort = "in" };
            model.Connections.Add(link);
            model.Selected = link;
            view.DataContext = model;
            var window = new Window
            {
                Content = view, Width = 400, Height = 200, WindowStyle = WindowStyle.None,
                ShowActivated = false, ShowInTaskbar = false, Left = -10000, Top = -10000, Opacity = 0
            };
            window.Show();
            Drain();
            Require(Links.GetPorts(view.Children[0]).Count == 1 && Links.GetAllowElementDrag(view) &&
                Links.GetShowOffscreenLinks(view) && Links.GetBundleGroupLinks(view), "XAML properties");
            Require(ReferenceEquals(Links.GetSelectedLink(view), link), "Initial selection");
            Require(Links.GetBundleMembers(view, link).Count == 1, "Projected connection");
            Require(ReferenceEquals(Links.HitTest(view, new Point(160, 70)), link), "Bézier hit");
            Require(link.Equals(link with { }) && !link.Equals(link with { SourcePort = "other" }), "Record equality");
            Links.SetShape(view, LinkShape.RoundedStep);
            Drain();
            Require(ReferenceEquals(Links.HitTest(view, new Point(160, 70 + 140 * .42 * .4)), link), "Rounded step hit");
            Require(Links.DeleteSelected(view), "Delete");
            Drain();
            Require(model.Connections.Count == 0 && model.Selected == null &&
                BindingOperations.IsDataBound(view, Links.SelectedLinkProperty), "Two-way binding after deletion");
            window.Close();
            app.Shutdown();
            Console.WriteLine("Passed on CLR " + Environment.Version + " with " + typeof(Link).Assembly.FullName);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void Drain() =>
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

    private static void Require(bool condition, string name)
    {
        if (!condition)
            throw new InvalidOperationException(name);
    }
}

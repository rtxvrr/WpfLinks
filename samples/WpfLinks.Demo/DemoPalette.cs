// SPDX-License-Identifier: MPL-2.0
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

internal static class DemoPalette
{
    internal static void ApplyTo(Window window, CheckBox? contrast = null, CheckBox? motion = null,
        FrameworkElement? host = null)
    {
        string[] names = ["Page", "Paper", "Ink", "Muted", "Rule", "Accent", "Wash", "Signal", "Hover", "Chosen", "PrimaryText"];
        var originals = names.Where(window.Resources.Contains).ToDictionary(key => key, key => window.Resources[key]);
        void Update()
        {
            var high = SystemParameters.HighContrast || contrast?.IsChecked == true;
            if (host != null)
                Links.SetHighContrast(host, contrast?.IsChecked == true ? true : null);
            foreach (var (name, brush) in originals)
            {
                var system = name switch
                {
                    "Page" or "Paper" or "Wash" or "Hover" or "Chosen" or "PrimaryText" => SystemColors.WindowBrush,
                    _ => SystemColors.WindowTextBrush
                };
                window.Resources[name] = high ? system : brush;
            }
            if (motion != null)
                motion.Content = SystemParameters.ClientAreaAnimation ? "Reduce motion" : "Motion off in Windows";
        }

        void Changed(object? sender, PropertyChangedEventArgs e)
        {
            if (window.Dispatcher.CheckAccess())
                Update();
            else
                window.Dispatcher.InvokeAsync(Update);
        }

        if (contrast != null)
        {
            contrast.Checked += (_, _) => Update();
            contrast.Unchecked += (_, _) => Update();
        }
        window.Loaded += (_, _) =>
        {
            SystemParameters.StaticPropertyChanged += Changed;
            Update();
        };
        window.Closed += (_, _) => SystemParameters.StaticPropertyChanged -= Changed;
    }
}

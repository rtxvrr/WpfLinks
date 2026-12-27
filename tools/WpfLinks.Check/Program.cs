// SPDX-License-Identifier: MPL-2.0
using System.Xml;
using WpfLinks.Check;

if (args.Length == 0 || args is ["--help"])
{
    Console.WriteLine("WpfLinks.Check view.xaml [another.xaml ...]");
    Console.WriteLine("Check complete XAML host declarations. Templates and dynamic IDs are ignored.");
    return args.Length == 0 ? 2 : 0;
}

int exit = 0;
foreach (var path in args)
{
    try
    {
        using var source = File.OpenText(path);
        foreach (var item in XamlInspector.Inspect(source))
        {
            Console.WriteLine($"{path}({item.Line},{item.Column}): warning {item.Code}: {item.Message}");
            exit = Math.Max(exit, 1);
        }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or ArgumentException)
    {
        Console.Error.WriteLine($"{path}: {ex.Message}");
        exit = 2;
    }
}
return exit;

// SPDX-License-Identifier: MPL-2.0
global using System;
global using System.Collections.Generic;
global using System.Linq;
#if NETFRAMEWORK
global using BundleLinks = System.Collections.ObjectModel.ReadOnlyCollection<WpfLinks.Link>;
#else
global using BundleLinks = System.Collections.Generic.IReadOnlyList<WpfLinks.Link>;
#endif

#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    // Roslyn uses this marker in the metadata for init-only properties.
    internal static class IsExternalInit { }
}
#endif

namespace WpfLinks
{
    internal static class Compatibility
    {
        internal static bool IsFinite(double n) => !double.IsInfinity(n) && !double.IsNaN(n);

        internal static double Clamp(double value, double min, double max) =>
            Math.Min(max, Math.Max(min, value));

        internal static bool IsBlank(string? value)
        {
#if NET35
            if (value == null)
                return true;
            foreach (var c in value)
                if (!char.IsWhiteSpace(c))
                    return false;
            return true;
#else
            return string.IsNullOrWhiteSpace(value);
#endif
        }

#if NETFRAMEWORK
        internal static bool TryAdd<TKey, TValue>(this Dictionary<TKey, TValue> items, TKey key, TValue value)
        {
            if (items.ContainsKey(key))
                return false;
            items.Add(key, value);
            return true;
        }

        internal static TValue? GetValueOrDefault<TKey, TValue>(this Dictionary<TKey, TValue> items, TKey key) =>
            items.TryGetValue(key, out var value) ? value : default;

        internal static bool Remove<TKey, TValue>(this Dictionary<TKey, TValue> items, TKey key, out TValue value) =>
            items.TryGetValue(key, out value) && items.Remove(key);

        internal static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
        {
            key = pair.Key;
            value = pair.Value;
        }
#endif
    }
}

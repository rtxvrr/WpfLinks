// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks;

internal readonly record struct Anchor(Point Origin, Vector Horizontal, Vector Vertical)
{
    public Point Center => Origin + (Horizontal + Vertical) * 0.5;

    private double Determinant => Vector.CrossProduct(Horizontal, Vertical);

    public bool IsValid =>
        IsFinite(Origin) && IsFinite(Origin + Horizontal) && IsFinite(Origin + Vertical)
        && IsFinite(Origin + Horizontal + Vertical) && IsFinite(Center)
        && Compatibility.IsFinite(Determinant) && Determinant != 0;

    public bool Contains(Point point)
    {
        if (!IsValid || !IsFinite(point))
            return false;

        var local = ToLocal(point - Center);
        const double half = 0.5 + 1e-12;
        return Math.Abs(local.X) <= half && Math.Abs(local.Y) <= half;
    }

    public Point EdgeToward(Point target)
    {
        var center = Center;
        if (!IsFinite(center))
            return IsFinite(Origin) ? Origin : default;
        if (!IsValid || !IsFinite(target))
            return center;

        var direction = target - center;
        var local = ToLocal(direction);
        var extent = Math.Max(Math.Abs(local.X), Math.Abs(local.Y));
        if (extent == 0 || !Compatibility.IsFinite(extent))
            return center;

        // The first local coordinate to reach ±0.5 determines the intersected side.
        return center + direction / extent * 0.5;
    }

    private Vector ToLocal(Vector offset) => new(
        Vector.CrossProduct(offset, Vertical) / Determinant,
        Vector.CrossProduct(Horizontal, offset) / Determinant);

    private static bool IsFinite(Point point) =>
        Compatibility.IsFinite(point.X) && Compatibility.IsFinite(point.Y);
}

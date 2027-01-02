using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using H3;
using H3.Algorithms;
using H3.Extensions;
using H3.Model;

namespace VirtualArboretum.Environment.World;

/// <summary>A part of the world that gardeners share: one H3 cell of size 3, about 120 km across (ADR 0045, 2B).</summary>
public sealed record Region
{
    /// <summary>The H3 size of every region.</summary>
    public const int Size = 3;

    private readonly H3Index _index;

    private Region(H3Index index)
    {
        _index = index;
        Code = ((ulong)index).ToString("x15", CultureInfo.InvariantCulture);
    }

    /// <summary>Its number in the usual form: 15 lower-case hexadecimal digits.</summary>
    public string Code { get; }

    /// <summary>What is made up about it is drawn from this.</summary>
    public long Seed => unchecked((long)(ulong)_index);

    /// <summary>The number of its zone: the H3 cell of the next larger size, which holds seven regions, one in the middle and six around it (ADR 0050, 11B).</summary>
    public long Zone => unchecked((long)(ulong)_index.GetParentForResolution(Size - 1));

    /// <summary>The same in the usual form, like <see cref="Code"/>.</summary>
    public string ZoneCode => ((ulong)_index.GetParentForResolution(Size - 1)).ToString("x15", CultureInfo.InvariantCulture);

    /// <summary>How far it is from the middle of this region to that of another, in kilometres.</summary>
    public double DistanceTo(Region other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var ((here, hereEast), (there, thereEast)) = (Middle, other.Middle);
        var (north, east) = (Math.Sin(double.DegreesToRadians(there - here) / 2), Math.Sin(double.DegreesToRadians(thereEast - hereEast) / 2));
        var part = (north * north) + (Math.Cos(double.DegreesToRadians(here)) * Math.Cos(double.DegreesToRadians(there)) * east * east);
        return 2 * 6371 * Math.Asin(Math.Min(1, Math.Sqrt(part)));
    }

    /// <summary>The zones that touch one.</summary>
    public static IReadOnlyCollection<long> ZonesAround(long zone) =>
        [.. new H3Index(unchecked((ulong)zone)).GridDiskDistances(1).Where(cell => cell.Distance == 1).Select(cell => unchecked((long)(ulong)cell.Index))];

    /// <summary>The region that a gardener's hexagon belongs to. Near a border a little of the hexagon can lie outside it.</summary>
    public static Region Of(Hexagon hexagon)
    {
        ArgumentNullException.ThrowIfNull(hexagon);
        return new Region(new H3Index(ulong.Parse(hexagon.Code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).GetParentForResolution(Size));
    }

    /// <summary>The region around a point.</summary>
    public static Region At(double latitude, double longitude) => new(CellAt(latitude, longitude, Size));

    /// <summary>Reads a region's number. False if it isn't one, or is of another size.</summary>
    public static bool TryParse(string? code, [NotNullWhen(true)] out Region? region)
    {
        region = null;
        if (code is not { Length: 15 } || !ulong.TryParse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        var index = new H3Index(number);
        if (!index.IsValidCell || index.Resolution != Size)
        {
            return false;
        }

        region = new Region(index);
        return region.Code == code; // capital letters are not the usual form
    }

    /// <summary>Whether a point lies in it.</summary>
    public bool Contains(double latitude, double longitude) => At(latitude, longitude) == this;

    /// <summary>Its middle, in degrees north and east.</summary>
    public (double Latitude, double Longitude) Middle
    {
        get
        {
            var middle = _index.ToLatLng();
            return (middle.LatitudeDegrees, middle.LongitudeDegrees);
        }
    }

    /// <summary>The hexagon of a gardener's size around a point.</summary>
    public static Hexagon HexagonAt(double latitude, double longitude) =>
        Hexagon.Parse(((ulong)CellAt(latitude, longitude, Hexagon.Size)).ToString("x15", CultureInfo.InvariantCulture));

    /// <inheritdoc/>
    public bool Equals(Region? other) => other is not null && other.Code == Code;

    /// <inheritdoc/>
    public override int GetHashCode() => Code.GetHashCode(StringComparison.Ordinal);

    /// <inheritdoc/>
    public override string ToString() => Code;

    private static H3Index CellAt(double latitude, double longitude, int size) =>
        H3Index.FromLatLng(new LatLng(double.DegreesToRadians(latitude), double.DegreesToRadians(longitude)), size);
}

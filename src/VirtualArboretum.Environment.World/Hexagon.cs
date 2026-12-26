using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using H3;
using H3.Extensions;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// A place on the map: one H3 cell of size 4, about 45 km across (ADR 0029, 4C). Only its number is ever sent or stored.
/// </summary>
public sealed record Hexagon
{
    /// <summary>The H3 size of every place.</summary>
    public const int Size = 4;

    private Hexagon(string code, H3Index index)
    {
        Code = code;
        Seed = unchecked((long)(ulong)index);
        var middle = index.ToLatLng();
        (Latitude, Longitude) = (middle.LatitudeDegrees, middle.LongitudeDegrees);
    }

    /// <summary>Its number in the usual form: 15 lower-case hexadecimal digits.</summary>
    public string Code { get; }

    /// <summary>What its made-up weather is drawn from.</summary>
    public long Seed { get; }

    /// <summary>The latitude of its middle, in degrees north. For working things out, never for storing or logging.</summary>
    internal double Latitude { get; }

    /// <summary>The longitude of its middle, in degrees east.</summary>
    internal double Longitude { get; }

    /// <summary>Reads a hexagon's number. False if it isn't one, or is of another size.</summary>
    public static bool TryParse(string? code, [NotNullWhen(true)] out Hexagon? hexagon)
    {
        hexagon = null;
        if (code is not { Length: 15 }
            || code.Any(digit => digit is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
            || !ulong.TryParse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        var index = new H3Index(number);
        if (!index.IsValidCell || index.Resolution != Size)
        {
            return false;
        }

        hexagon = new Hexagon(code, index);
        return true;
    }

    /// <summary>Reads a number that was checked before.</summary>
    public static Hexagon Parse(string code) =>
        TryParse(code, out var hexagon) ? hexagon : throw new FormatException("That is not the number of a hexagon of size 4.");

    /// <summary>Hides the middle, which a record would print.</summary>
    public override string ToString() => Code;
}

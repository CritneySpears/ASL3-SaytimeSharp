using System.Globalization;
using System.Text.RegularExpressions;

namespace Asl3Saytime.Weather;

internal readonly record struct GeoPoint(double Latitude, double Longitude)
{
    private static readonly Regex CoordinatePattern = new(
        @"^\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public GeoPoint Rounded(int decimals = 4) => new(
        Math.Round(Latitude, decimals, MidpointRounding.AwayFromZero),
        Math.Round(Longitude, decimals, MidpointRounding.AwayFromZero));

    public string ToQuery()
    {
        var rounded = Rounded();
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{rounded.Latitude.ToString("0.####", CultureInfo.InvariantCulture)},{rounded.Longitude.ToString("0.####", CultureInfo.InvariantCulture)}");
    }

    public static bool TryParse(string location, out GeoPoint point)
    {
        point = default;
        var match = CoordinatePattern.Match(location);
        if (!match.Success)
        {
            return false;
        }

        if (!double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
        {
            return false;
        }

        if (lat is < -90 or > 90 || lon is < -180 or > 180)
        {
            return false;
        }

        point = new GeoPoint(lat, lon);
        return true;
    }
}

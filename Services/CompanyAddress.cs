namespace GamexBusinessPage.Services;

/// <summary>
/// The company's address, written exactly as in its Google Business Profile. Google
/// compares the two, so a change there has to be repeated here and the other way round.
/// </summary>
public static class CompanyAddress
{
    public const string Street = "Osiek 233a";
    public const string PostalCode = "32-300";
    public const string City = "Olkusz";

    /// <summary>"Osiek 233a, 32-300 Olkusz"</summary>
    public const string Text = $"{Street}, {PostalCode} {City}";

    /// <summary>The pin of the Google Business Profile.</summary>
    public const double Latitude = 50.2598535;
    public const double Longitude = 19.6032023;

    /// <summary>Opens Google Maps with the route from where the visitor is.</summary>
    public static readonly string DirectionsUrl =
        "https://www.google.com/maps/dir/?api=1&destination=" + Uri.EscapeDataString($"PPUH Gamex mgr.inż Grzegorz Żurek, {Text}");
}

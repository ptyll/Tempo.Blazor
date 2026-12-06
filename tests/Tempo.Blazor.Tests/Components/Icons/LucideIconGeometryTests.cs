using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Tempo.Blazor.Components.Icons;

namespace Tempo.Blazor.Tests.Components.Icons;

/// <summary>
/// F8 review L6: the F8 icon batch must be the lucide geometry, not a look-alike. Each icon's inner
/// markup is pinned to the lucide-static 1.55 elements (ISC), copied from the reference SVGs.
/// </summary>
public class LucideIconGeometryTests
{
    // Element markup copied verbatim from the lucide-static 1.55 reference (ISC). Attribute order is
    // normalised away; the geometry is what the assertion pins.
    public static readonly (string Name, string Elements)[] F8Icons =
    [
        ("tablet", "<rect width='16' height='20' x='4' y='2' rx='2' ry='2'/><line x1='12' x2='12.01' y1='18' y2='18'/>"),
        ("panel-left", "<rect width='18' height='18' x='3' y='3' rx='2'/><path d='M9 3v18'/>"),
        ("panel-left-close", "<rect width='18' height='18' x='3' y='3' rx='2'/><path d='M9 3v18'/><path d='m16 15-3-3 3-3'/>"),
        ("panel-right", "<rect width='18' height='18' x='3' y='3' rx='2'/><path d='M15 3v18'/>"),
        ("group", "<path d='M3 7V5c0-1.1.9-2 2-2h2'/><path d='M17 3h2c1.1 0 2 .9 2 2v2'/><path d='M21 17v2c0 1.1-.9 2-2 2h-2'/><path d='M7 21H5c-1.1 0-2-.9-2-2v-2'/><rect width='7' height='5' x='7' y='7' rx='1'/><rect width='7' height='5' x='10' y='12' rx='1'/>"),
        ("ungroup", "<rect x='11' y='14' width='10' height='7' rx='2'/><rect x='3' y='3' width='10' height='7' rx='2'/>"),
        ("magnet", "<path d='m12 15 4 4'/><path d='M2.352 10.648a1.205 1.205 0 0 0 0 1.704l2.296 2.296a1.205 1.205 0 0 0 1.704 0l6.029-6.029a1 1 0 1 1 3 3l-6.029 6.029a1.205 1.205 0 0 0 0 1.704l2.296 2.296a1.205 1.205 0 0 0 1.704 0l6.365-6.367A1 1 0 0 0 8.716 4.282z'/><path d='m5 8 4 4'/>"),
        ("spline", "<circle cx='19' cy='5' r='2'/><circle cx='5' cy='19' r='2'/><path d='M5 17A12 12 0 0 1 17 5'/>"),
        ("bring-to-front", "<rect x='8' y='8' width='8' height='8' rx='2'/><path d='M4 10a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2'/><path d='M14 20a2 2 0 0 0 2 2h4a2 2 0 0 0 2-2v-4a2 2 0 0 0-2-2'/>"),
        ("send-to-back", "<rect x='14' y='14' width='8' height='8' rx='2'/><rect x='2' y='2' width='8' height='8' rx='2'/><path d='M7 14v1a2 2 0 0 0 2 2h1'/><path d='M14 7h1a2 2 0 0 1 2 2v1'/>"),
        ("align-horizontal-distribute-center", "<rect width='6' height='14' x='4' y='5' rx='2'/><rect width='6' height='10' x='14' y='7' rx='2'/><path d='M17 22v-5'/><path d='M17 7V2'/><path d='M7 22v-3'/><path d='M7 5V2'/>"),
        ("align-vertical-distribute-center", "<path d='M22 17h-3'/><path d='M22 7h-5'/><path d='M5 17H2'/><path d='M7 7H2'/><rect x='5' y='14' width='14' height='6' rx='2'/><rect x='7' y='4' width='10' height='6' rx='2'/>"),
        ("align-vertical-justify-center", "<rect width='14' height='6' x='5' y='16' rx='2'/><rect width='10' height='6' x='7' y='2' rx='2'/><path d='M2 12h20'/>"),
        ("align-vertical-space-between", "<rect width='14' height='6' x='5' y='15' rx='2'/><rect width='10' height='6' x='7' y='3' rx='2'/><path d='M2 21h20'/><path d='M2 3h20'/>"),
        ("align-vertical-space-around", "<rect width='10' height='6' x='7' y='9' rx='2'/><path d='M22 20H2'/><path d='M22 4H2'/>"),
        ("scan", "<path d='M3 7V5a2 2 0 0 1 2-2h2'/><path d='M17 3h2a2 2 0 0 1 2 2v2'/><path d='M21 17v2a2 2 0 0 1-2 2h-2'/><path d='M7 21H5a2 2 0 0 1-2-2v-2'/>"),
        ("corner-up-left", "<path d='M20 20v-7a4 4 0 0 0-4-4H4'/><path d='M9 14 4 9l5-5'/>"),
    ];

    // F2 review: the dashboard widget registry names dollar-sign and percent, so both must be the
    // lucide geometry too — not a look-alike.
    public static readonly (string Name, string Elements)[] DashboardIcons =
    [
        ("dollar-sign", "<line x1='12' x2='12' y1='2' y2='22'/><path d='M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6'/>"),
        ("percent", "<line x1='19' x2='5' y1='5' y2='19'/><circle cx='6.5' cy='6.5' r='2.5'/><circle cx='17.5' cy='17.5' r='2.5'/>"),
    ];

    // Phase 7 review: the submission timeline's mail-x (bounced) and shield-check (verification
    // completed) markers are registered built-ins, so both must be the lucide geometry too.
    public static readonly (string Name, string Elements)[] SigningTimelineIcons =
    [
        ("mail-x", "<path d='M22 13.5V6a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h8.5'/><path d='m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7'/><path d='m17 17 4 4'/><path d='m21 17-4 4'/>"),
        ("shield-check", "<path d='M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z'/><path d='m9 12 2 2 4-4'/>"),
    ];

    public static IEnumerable<object[]> Icons => F8Icons.Select(icon => new object[] { icon.Name, icon.Elements });

    public static IEnumerable<object[]> DashboardIconsData => DashboardIcons.Select(icon => new object[] { icon.Name, icon.Elements });

    public static IEnumerable<object[]> SigningTimelineIconsData => SigningTimelineIcons.Select(icon => new object[] { icon.Name, icon.Elements });

    // 2.17 Fáze 5: BeautyFans AppIcons / RegisterStudioIcons names that were missing from IconNames.
    // Geometry is lucide-static 0.544.0 (ISC), the same vintage the existing batches pin.
    public static readonly (string Name, string Elements)[] BeautyFansIcons =
    [
        ("coins", "<circle cx='8' cy='8' r='6'/><path d='M18.09 10.37A6 6 0 1 1 10.34 18'/><path d='M7 6h1v4'/><path d='m16.71 13.88.7.71-2.82 2.82'/>"),
        ("credit-card", "<rect width='20' height='14' x='2' y='5' rx='2'/><line x1='2' x2='22' y1='10' y2='10'/>"),
        ("image-off", "<line x1='2' x2='22' y1='2' y2='22'/><path d='M10.41 10.41a2 2 0 1 1-2.83-2.83'/><line x1='13.5' x2='6' y1='13.5' y2='21'/><line x1='18' x2='21' y1='12' y2='15'/><path d='M3.59 3.59A1.99 1.99 0 0 0 3 5v14a2 2 0 0 0 2 2h14c.55 0 1.052-.22 1.41-.59'/><path d='M21 15V5a2 2 0 0 0-2-2H9'/>"),
        ("video-off", "<path d='M10.66 6H14a2 2 0 0 1 2 2v2.5l5.248-3.062A.5.5 0 0 1 22 7.87v8.196'/><path d='M16 16a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h2'/><path d='m2 2 20 20'/>"),
        ("clapperboard", "<path d='M20.2 6 3 11l-.9-2.4c-.3-1.1.3-2.2 1.3-2.5l13.5-4c1.1-.3 2.2.3 2.5 1.3Z'/><path d='m6.2 5.3 3.1 3.9'/><path d='m12.4 3.4 3.1 4'/><path d='M3 11h18v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z'/>"),
        ("shield-alert", "<path d='M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z'/><path d='M12 8v4'/><path d='M12 16h.01'/>"),
        ("user-x", "<path d='M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2'/><circle cx='8.5' cy='7' r='4'/><line x1='18' y1='8' x2='23' y2='13'/><line x1='23' y1='8' x2='18' y2='13'/>"),
    ];

    public static IEnumerable<object[]> BeautyFansIconsData => BeautyFansIcons.Select(icon => new object[] { icon.Name, icon.Elements });

    [Theory]
    [MemberData(nameof(Icons))]
    public void F8Icon_MatchesTheLucideReference(string name, string reference)
    {
        MarkupElements(TmIcon.GetBuiltInSvg(name)).Should().Equal(MarkupElements(reference),
            "{0} must be the lucide geometry, not a look-alike", name);
    }

    [Theory]
    [MemberData(nameof(DashboardIconsData))]
    public void DashboardIcon_MatchesTheLucideReference(string name, string reference)
    {
        MarkupElements(TmIcon.GetBuiltInSvg(name)).Should().Equal(MarkupElements(reference),
            "{0} must be the lucide geometry, not a look-alike", name);
    }

    [Theory]
    [MemberData(nameof(SigningTimelineIconsData))]
    public void SigningTimelineIcon_MatchesTheLucideReference(string name, string reference)
    {
        MarkupElements(TmIcon.GetBuiltInSvg(name)).Should().Equal(MarkupElements(reference),
            "{0} must be the lucide geometry, not a look-alike", name);
    }

    [Theory]
    [MemberData(nameof(BeautyFansIconsData))]
    public void BeautyFansIcon_MatchesTheLucideReference(string name, string reference)
    {
        MarkupElements(TmIcon.GetBuiltInSvg(name)).Should().Equal(MarkupElements(reference),
            "{0} must be the lucide geometry, not a look-alike", name);
    }

    [Fact]
    public void BeautyFansIcon_NamesAreOnIconNames()
    {
        IconNames.Coins.Should().Be("coins");
        IconNames.CreditCard.Should().Be("credit-card");
        IconNames.ImageOff.Should().Be("image-off");
        IconNames.VideoOff.Should().Be("video-off");
        IconNames.Clapperboard.Should().Be("clapperboard");
        IconNames.ShieldAlert.Should().Be("shield-alert");
        IconNames.UserX.Should().Be("user-x");
    }

    private static IReadOnlyList<string> MarkupElements(string markup) =>
        XDocument.Parse($"<svg>{markup}</svg>").Root!.Elements().Select(Normalise).ToList();

    // Attribute order differs between the reference and the switch; compare the element name plus its
    // attributes sorted by name, with numbers canonicalised.
    private static string Normalise(XElement element)
    {
        var attributes = element.Attributes()
            .Select(attribute => $"{attribute.Name.LocalName}={Canonical(attribute.Value)}")
            .OrderBy(pair => pair, StringComparer.Ordinal);
        return element.Name.LocalName + " " + string.Join(" ", attributes);
    }

    private static string Canonical(string value) =>
        Regex.Replace(value, @"-?\d+(\.\d+)?", match =>
            double.Parse(match.Value, System.Globalization.CultureInfo.InvariantCulture)
                .ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
}

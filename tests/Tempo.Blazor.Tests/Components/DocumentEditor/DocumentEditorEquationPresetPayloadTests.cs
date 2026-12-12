using System.Text.Json;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Plan 48c82ec9 Fáze 7 — pins the equation palette presets to the canvas command payloads
/// (nary union, no-bar binomial, cases delimiter, overline bar, phi and emptyset).
/// </summary>
public sealed class DocumentEditorEquationPresetPayloadTests
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    [Theory]
    [InlineData("nary", "insertNary", "operator", "⋃")]
    [InlineData("phi", "insertMathSymbol", "symbol", "φ")]
    [InlineData("emptyset", "insertMathSymbol", "symbol", "∅")]
    [InlineData("overline", "insertBar", "position", "over")]
    public void Preset_MapsToCommandAndScalar(string preset, string command, string property, string expected)
    {
        var (actualCommand, payload) = TmDocumentEditor.BuildEquationCommandPayload(preset);
        actualCommand.Should().Be(command);
        JsonSerializer.SerializeToElement(payload, Json).GetProperty(property).GetString().Should().Be(expected);
    }

    [Fact]
    public void Binomial_IsDelimiterAroundNoBarFraction()
    {
        var (command, payload) = TmDocumentEditor.BuildEquationCommandPayload("binomial");
        command.Should().Be("insertDelimiter");
        var json = JsonSerializer.SerializeToElement(payload, Json);
        json.GetProperty("open").GetString().Should().Be("(");
        json.GetProperty("close").GetString().Should().Be(")");
        var fraction = json.GetProperty("content").GetProperty("elements")[0];
        fraction.GetProperty("type").GetString().Should().Be("fraction");
        fraction.GetProperty("fractionType").GetString().Should().Be("noBar");
    }

    [Fact]
    public void Cases_IsOpenBraceAroundTwoByOneMatrix()
    {
        var (command, payload) = TmDocumentEditor.BuildEquationCommandPayload("cases");
        command.Should().Be("insertDelimiter");
        var json = JsonSerializer.SerializeToElement(payload, Json);
        json.GetProperty("open").GetString().Should().Be("{");
        json.GetProperty("close").GetString().Should().Be("");
        var matrix = json.GetProperty("content").GetProperty("elements")[0];
        matrix.GetProperty("type").GetString().Should().Be("matrix");
        matrix.GetProperty("rows").GetArrayLength().Should().Be(2);
        matrix.GetProperty("rows")[0].GetProperty("cells").GetArrayLength().Should().Be(1);
    }
}

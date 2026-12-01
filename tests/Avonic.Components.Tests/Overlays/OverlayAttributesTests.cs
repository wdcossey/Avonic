using System.Globalization;
using Avonic.Components.Overlays;

namespace Avonic.Components.Tests.Overlays;

/// <summary>
/// <c>htmlAttributes</c> as Ionic's spread gives it to the alert, the action sheet, the toast and the loading, as Stencil's
/// <c>setAccessor</c> writes each value: a missing, null or <c>false</c> attribute isn't there, <c>true</c> is an empty one, a value
/// is written as JavaScript's <c>String()</c>, <c>id</c> is a property on a part and an attribute on the host, an empty <c>id</c>
/// or <c>aria-label</c> names nothing, and <c>role</c> and <c>aria-checked</c> are compared as the values themselves, as
/// <c>action-sheet.js</c> reads them. The expected values were measured in Chromium with Ionic 9.0.11's alert and toast.
/// </summary>
public class OverlayAttributesTests
{
    private static Dictionary<string, object?> Attributes(string key, object? value) => new() { [key] = value };

    [Fact]
    public void Read_Gives_A_String_As_It_Is()
    {
        Assert.Equal("Close the toast", OverlayAttributes.Read(Attributes("aria-label", "Close the toast"), "aria-label"));
    }

    [Fact]
    public void Read_Keeps_An_Empty_String_As_The_Spread_Sets_An_Empty_Attribute()
    {
        Assert.Equal("", OverlayAttributes.Read(Attributes("aria-label", ""), "aria-label"));
    }

    [Fact]
    public void Read_Gives_A_Number_As_Its_Digits()
    {
        Assert.Equal("3", OverlayAttributes.Read(Attributes("maxlength", 3), "maxlength"));
    }

    [Fact]
    public void Read_Gives_An_Empty_Attribute_For_True_And_None_For_False()
    {
        Assert.Equal("", OverlayAttributes.Read(Attributes("aria-label", true), "aria-label"));
        Assert.Null(OverlayAttributes.Read(Attributes("aria-label", false), "aria-label"));
        Assert.Equal("false", OverlayAttributes.Read(Attributes("aria-label", "false"), "aria-label"));
    }

    [Fact]
    public void Read_Writes_A_Fraction_As_JavaScript_Does_In_Any_Culture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Equal("1.5", OverlayAttributes.Read(Attributes("aria-label", 1.5), "aria-label"));
            Assert.Equal("1e+21", OverlayAttributes.Read(Attributes("maxlength", 1e21), "maxlength"));
            Assert.Equal("1e-7", OverlayAttributes.Read(Attributes("maxlength", 1e-7), "maxlength"));
            Assert.Equal("2.5", OverlayAttributes.Read(Attributes("maxlength", 2.5m), "maxlength"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(1.5, "1.5")]
    [InlineData(1e21, "1e+21")]
    [InlineData(1e-7, "1e-7")]
    [InlineData(0.000001, "0.000001")]
    [InlineData(1e16, "10000000000000000")]
    [InlineData(123456789012345680000.0, "123456789012345680000")]
    [InlineData(123.456, "123.456")]
    [InlineData(-0.0, "0")]
    [InlineData(double.NaN, "NaN")]
    [InlineData(double.PositiveInfinity, "Infinity")]
    [InlineData(double.NegativeInfinity, "-Infinity")]
    [InlineData(-1.5e-10, "-1.5e-10")]
    [InlineData(5e-324, "5e-324")]
    [InlineData(1.7976931348623157e308, "1.7976931348623157e+308")]
    [InlineData(0.30000000000000004, "0.30000000000000004")]
    [InlineData(100.0, "100")]
    [InlineData(0.001, "0.001")]
    public void Text_Of_A_Double_Is_JavaScripts_String(double value, string expected)
    {
        // node -e 'console.log(String(v))' for each.
        Assert.Equal(expected, OverlayAttributes.Text(value));
    }

    [Fact]
    public void Text_Of_A_Float_Is_Its_Own_Shortest_Digits()
    {
        // As the app wrote it: 0.1f widened to a double would be 0.10000000149011612.
        Assert.Equal("0.1", OverlayAttributes.Text(0.1f));
        Assert.Equal("1e+21", OverlayAttributes.Text(1e21f));
    }

    [Fact]
    public void Text_Of_A_Boolean_Is_Javascripts()
    {
        Assert.Equal("true", OverlayAttributes.Text(true));
        Assert.Equal("false", OverlayAttributes.Text(false));
        Assert.Null(OverlayAttributes.Text(null));
    }

    [Fact]
    public void Text_Of_A_List_Is_Its_Items_Joined_By_Commas_And_Of_A_Plain_Object_Is_Object_Object()
    {
        // Measured: aria-label ['a', 'b'] is "a,b", { k: 1 } is "[object Object]".
        Assert.Equal("a,b", OverlayAttributes.Text(new[] { "a", "b" }));
        Assert.Equal("1.5,,true", OverlayAttributes.Text(new object?[] { 1.5, null, true }));
        Assert.Equal("[object Object]", OverlayAttributes.Text(new object()));
        Assert.Equal("[object Object]", OverlayAttributes.Text(new Dictionary<string, object?> { ["k"] = 1 }));
        Assert.Equal("a,b", OverlayAttributes.Read(Attributes("aria-label", new List<string> { "a", "b" }), "aria-label"));
    }

    [Theory]
    [InlineData(" +5abc", 5)]
    [InlineData("1.5", 1)]
    [InlineData("1e+21", 1)]
    [InlineData("007", 7)]
    [InlineData("\t\n12", 12)]
    [InlineData("abc", null)]
    [InlineData("-1", null)]
    [InlineData("-0", 0)]
    [InlineData("", null)]
    [InlineData("99999999999", null)]
    [InlineData(null, null)]
    public void NonNegativeInteger_Is_HTMLs_Parse(string? text, int? expected)
    {
        Assert.Equal(expected, OverlayAttributes.NonNegativeInteger(text));
    }

    [Fact]
    public void Read_On_The_Host_Gives_No_Attribute_For_A_List_Or_An_Object_As_Stencil_Sets_A_Property()
    {
        // Measured: aria-label ['a', 'b'] or { k: 1 } on a toast's host is none; 1.5 is "1.5" and true "".
        Assert.Null(OverlayAttributes.AriaLabel(Attributes("aria-label", new[] { "a", "b" }), onHost: true));
        Assert.Null(OverlayAttributes.AriaLabel(Attributes("aria-label", new Dictionary<string, object?> { ["k"] = 1 }), onHost: true));
        Assert.Equal("1.5", OverlayAttributes.AriaLabel(Attributes("aria-label", 1.5), onHost: true));
        Assert.Equal("a,b", OverlayAttributes.AriaLabel(Attributes("aria-label", new[] { "a", "b" }), onHost: false));
    }

    [Fact]
    public void Has_Is_Any_Value_But_Missing_Null_Or_False_As_A_Boolean_Attribute_Is_There_Whatever_Its_Value()
    {
        // readonly="" , "0", "false" are all read-only in Chromium; false and null leave the attribute out.
        Assert.True(OverlayAttributes.Has(Attributes("readonly", ""), "readonly"));
        Assert.True(OverlayAttributes.Has(Attributes("readonly", true), "readonly"));
        Assert.True(OverlayAttributes.Has(Attributes("readonly", 0), "readonly"));
        Assert.True(OverlayAttributes.Has(Attributes("readonly", "false"), "readonly"));
        Assert.False(OverlayAttributes.Has(Attributes("readonly", false), "readonly"));
        Assert.False(OverlayAttributes.Has(Attributes("readonly", null), "readonly"));
        Assert.False(OverlayAttributes.Has(Attributes("id", "x"), "readonly"));
        Assert.False(OverlayAttributes.Has(null, "readonly"));
    }

    [Fact]
    public void Read_Gives_Nothing_For_A_Missing_Or_Null_Key_Or_No_Dictionary()
    {
        Assert.Null(OverlayAttributes.Read(Attributes("id", "x"), "aria-label"));
        Assert.Null(OverlayAttributes.Read(Attributes("aria-label", null), "aria-label"));
        Assert.Null(OverlayAttributes.Read(null, "aria-label"));
    }

    [Fact]
    public void Id_Is_The_Id_And_Nothing_When_It_Is_Empty_Or_Missing()
    {
        foreach (var onHost in new[] { false, true })
        {
            Assert.Equal("my-toast", OverlayAttributes.Id(Attributes("id", "my-toast"), onHost));
            Assert.Equal("7", OverlayAttributes.Id(Attributes("id", 7), onHost));
            Assert.Equal("1.5", OverlayAttributes.Id(Attributes("id", 1.5), onHost));
            Assert.Equal("false", OverlayAttributes.Id(Attributes("id", "false"), onHost));
            Assert.Null(OverlayAttributes.Id(Attributes("id", ""), onHost));
            Assert.Null(OverlayAttributes.Id(Attributes("id", null), onHost));
            Assert.Null(OverlayAttributes.Id(Attributes("aria-label", "A toast"), onHost));
            Assert.Null(OverlayAttributes.Id(null, onHost));
        }
    }

    [Fact]
    public void Id_Of_A_Boolean_On_A_Part_Is_Its_Text_As_The_Property_Sets_It()
    {
        // A toast's button, an alert input: id="true", id="false".
        Assert.Equal("true", OverlayAttributes.Id(Attributes("id", true), onHost: false));
        Assert.Equal("false", OverlayAttributes.Id(Attributes("id", false), onHost: false));
    }

    [Fact]
    public void Id_Of_A_Boolean_On_The_Host_Is_The_Attribute_Stencil_Writes_After_The_Property()
    {
        // The toast's host: id="" for true, which names nothing, and no id for false.
        Assert.Null(OverlayAttributes.Id(Attributes("id", true), onHost: true));
        Assert.Null(OverlayAttributes.Id(Attributes("id", false), onHost: true));
    }

    [Fact]
    public void AriaLabel_Is_The_Label_And_Nothing_When_It_Is_Empty_Or_Missing()
    {
        Assert.Equal("Busy", OverlayAttributes.AriaLabel(Attributes("aria-label", "Busy"), onHost: false));
        Assert.Null(OverlayAttributes.AriaLabel(Attributes("aria-label", ""), onHost: false));
        Assert.Null(OverlayAttributes.AriaLabel(Attributes("aria-label", null), onHost: false));
        Assert.Null(OverlayAttributes.AriaLabel(Attributes("id", "busy"), onHost: false));
        Assert.Null(OverlayAttributes.AriaLabel(null, onHost: false));
    }

    [Fact]
    public void Is_Matches_Only_The_Same_String()
    {
        Assert.True(OverlayAttributes.Is(Attributes("role", "radio"), "role", "radio"));
        Assert.True(OverlayAttributes.Is(Attributes("aria-checked", "true"), "aria-checked", "true"));
        Assert.False(OverlayAttributes.Is(Attributes("role", "Radio"), "role", "radio"));
        Assert.False(OverlayAttributes.Is(Attributes("aria-checked", "false"), "aria-checked", "true"));
        Assert.False(OverlayAttributes.Is(Attributes("role", null), "role", "radio"));
        Assert.False(OverlayAttributes.Is(null, "role", "radio"));
    }

    [Fact]
    public void Is_Does_Not_Match_A_Value_That_Is_Not_A_String_As_Ionics_Strict_Comparison()
    {
        // action-sheet.js: htmlAttributes?.['aria-checked'] === 'true', which a boolean true never is.
        Assert.False(OverlayAttributes.Is(Attributes("aria-checked", true), "aria-checked", "true"));
    }
}

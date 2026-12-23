using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// The town's name (M1-06; <c>22</c> → Ownership): <see cref="TownNameRules.Check(GameContent, string)"/> applies the content's length and deny list and the
/// character rule, the same on the server and in the client; <see cref="CityRules.NameTown"/> marks the town named for the Chronicle. The
/// fixture's Chronicle content allows 3 to 12 characters and denies <c>admin</c>.
/// </summary>
public sealed class TownNameTests
{
    /// <summary>Names of letters of any script, digits, single spaces, hyphens and apostrophes pass.</summary>
    [Theory]
    [InlineData("Newford")]
    [InlineData("Новый Брод")]
    [InlineData("Ash-on-Lea")]
    [InlineData("O'Hara 2")]
    [InlineData("abc")]
    [InlineData("abcdefghijkl")]
    public void Check_AllowedName_Passes(string name) => Assert.Null(TownNameRules.Check(ChronicleContent, name));

    /// <summary>Too short or too long, counted in characters.</summary>
    [Theory]
    [InlineData("ab", TownNameError.TooShort)]
    [InlineData("", TownNameError.TooShort)]
    [InlineData("abcdefghijklm", TownNameError.TooLong)]
    public void Check_Length_IsRefused(string name, TownNameError error) => Assert.Equal(error, TownNameRules.Check(ChronicleContent, name));

    /// <summary>Other characters, a space at either end, two spaces in a row, or a hyphen first: refused.</summary>
    [Theory]
    [InlineData("А--Б")]
    [InlineData("А''Б")]
    [InlineData("А -Б")]
    [InlineData("А'-Б")]
    [InlineData("А\u200BБ")]
    [InlineData("А\u202EБ")]
    [InlineData("А\u00A0Б")]
    [InlineData("А\0Б")]
    [InlineData("Town!")]
    [InlineData("St. Ives")]
    [InlineData(" Town")]
    [InlineData("Town ")]
    [InlineData("To  wn")]
    [InlineData("-Town")]
    [InlineData("Town\n")]
    [InlineData("Town😀")]
    public void Check_BadCharacters_IsInvalidCharacter(string name) =>
        Assert.Equal(TownNameError.InvalidCharacter, TownNameRules.Check(ChronicleContent, name));

    /// <summary>A denied word anywhere in the name, in any case, is refused.</summary>
    [Theory]
    [InlineData("Admin")]
    [InlineData("TheADMINs")]
    public void Check_DeniedWord_IsDenied(string name) => Assert.Equal(TownNameError.Denied, TownNameRules.Check(ChronicleContent, name));

    /// <summary>Content without town-name rules names no town.</summary>
    [Fact]
    public void Check_ContentWithoutRules_IsUnavailable() => Assert.Equal(TownNameError.Unavailable, TownNameRules.Check(TestContent, "Newford"));

    /// <summary>Naming the town keeps the name in the city and marks it named (the Chronicle's <c>townNamed</c> goal); naming it again is Ok.</summary>
    [Fact]
    public void NameTown_ValidName_KeepsTheNameAndMarksTheTownNamed()
    {
        CityState city = City();

        RulesAssert.Ok(CityRules.NameTown(city, ChronicleContent, "Ashby"));
        RulesAssert.Ok(CityRules.NameTown(city, ChronicleContent, "Newford"));

        Assert.Equal("Newford", city.TownName);
        Assert.True(city.Chronicle.TownNamed);
    }

    /// <summary>A name the rules refuse is <c>INVALID_ARGUMENT</c> in the engine (the server refuses it before the lock) and changes nothing.</summary>
    [Fact]
    public void NameTown_RefusedName_IsInvalidArgumentAndChangesNothing()
    {
        CityState city = City();

        RulesAssert.Rejected(MutationErrorCode.InvalidArgument, city, c => CityRules.NameTown(c, ChronicleContent, "admin town"));

        Assert.Null(city.TownName);
        Assert.False(city.Chronicle.TownNamed);
    }

    /// <summary>A restored city keeps its name; a new city has none, so it shows the content's default.</summary>
    [Fact]
    public void CityState_TownName_IsRestored()
    {
        var restored = new CityState(0, 1, 1, 0, [], [], null, townName: "Newford");

        Assert.Equal("Newford", restored.TownName);
        Assert.Null(City().TownName);
    }

    /// <summary>The content's default name is read, and a default the town-name rules refuse is refused.</summary>
    [Fact]
    public void Content_DefaultName_IsReadAndMustPassTheRules()
    {
        Assert.Equal("Newford", ChronicleContent.TownName!.DefaultName);
        ContentAssert.SingleError(
            ContentFixture.ValidWith(data => data.TownName = new TownNameData { MinLength = 3, MaxLength = 12, Deny = ["admin"], DefaultName = "Admintown" }),
            ContentErrorCode.InvalidValue,
            "townName.defaultName");
    }

    /// <summary>The content reads the town-name section; a minimum above the maximum or below 1 is refused.</summary>
    [Fact]
    public void Content_TownNameRules_AreReadAndChecked()
    {
        Assert.Equal((3, 12, "admin"), (ChronicleContent.TownName!.MinLength, ChronicleContent.TownName.MaxLength, string.Join(",", ChronicleContent.TownName.Deny)));
        ContentAssert.SingleError(
            ContentFixture.ValidWith(data => data.TownName = new TownNameData { MinLength = 5, MaxLength = 4, Deny = [], DefaultName = "Newford" }),
            ContentErrorCode.InvalidValue,
            "townName.maxLength");
        ContentAssert.SingleError(
            ContentFixture.ValidWith(data => data.TownName = new TownNameData { MinLength = 0, MaxLength = 4, Deny = [], DefaultName = "Abc" }),
            ContentErrorCode.NotPositive,
            "townName.minLength");
    }

    /// <summary>A <c>townNamed</c> goal is refused only when nothing can name the town: content without town-name rules.</summary>
    [Fact]
    public void Content_TownNamedGoalWithoutRules_IsUnreachable() =>
        ContentAssert.SingleError(
            ContentFixture.ValidWithChronicle(data => data.TownName = null),
            ContentErrorCode.GoalUnreachable,
            "chapters[3].goals[g_named].condition");
}

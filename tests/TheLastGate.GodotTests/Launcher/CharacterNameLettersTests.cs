using GdUnit4;
using TheLastGate.Launcher;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Launcher;

[TestSuite]
public class CharacterNameLettersTests
{
    [TestCase]
    public void LettersOfEitherCase_AreKept() =>
        AssertThat(CharacterNameLetters.Keep("WorldOfSlaying")).IsEqual("WorldOfSlaying");

    [TestCase]
    public void DigitsSpacesAndPunctuation_AreDropped() =>
        AssertThat(CharacterNameLetters.Keep("Sir Bob 2nd-of_Ix!")).IsEqual("SirBobndofIx");

    [TestCase]
    public void LettersOutsideAToZ_AreDropped() =>
        AssertThat(CharacterNameLetters.Keep("Zoë Ångström")).IsEqual("Zongstrm");
}

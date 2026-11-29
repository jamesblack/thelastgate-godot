using GdUnit4;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Saves;

[TestSuite]
public sealed class ServerFilesTests
{
    [TestCase]
    public void Name_JoinsThePrefixHostAndPort()
    {
        AssertThat(ServerFiles.Name("TLGMap_", "play.example.com", 5555)).IsEqual("TLGMap_play.example.com_5555.dat");
    }

    [TestCase]
    public void Name_ReplacesCharactersAFileNameCanNotHold()
    {
        AssertThat(ServerFiles.Name("TLGMap_", "bad:host/name\\x", 1)).IsEqual("TLGMap_bad_host_name_x_1.dat");
    }

    [TestCase]
    public void SdlClientPath_IsInTheCurrentClientsSettingsFolder()
    {
        AssertThat(ServerFiles.SdlClientPath("TLGMap_", "tlg.abyss.codes", 5555))
            .IsEqual(SdlClientFolder.FilePath("TLGMap_tlg.abyss.codes_5555.dat"));
    }
}

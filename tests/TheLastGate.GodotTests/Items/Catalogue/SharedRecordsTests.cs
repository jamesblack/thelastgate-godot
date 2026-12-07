using System.Text;
using GdUnit4;
using TheLastGate.Items.Catalogue;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Items.Catalogue;

[TestSuite]
public class SharedRecordsTests
{
    [TestCase]
    public void ToBytes_RoundTripsTheFingerprints()
    {
        var records = SharedRecords.Empty();
        records.Remember("abc", "1|2||Gorn");

        var read = SharedRecords.FromBytes(records.ToBytes())!;

        AssertThat(read.Fingerprint("abc")).IsEqual("1|2||Gorn");
        AssertThat(read.Changed).IsFalse();
    }

    [TestCase]
    public void Remember_OnlyCountsAsAChangeWhenTheFingerprintDiffers()
    {
        var records = SharedRecords.Empty();
        records.Remember("abc", "one");
        records.ClearChanged();

        records.Remember("abc", "one");

        AssertThat(records.Changed).IsFalse();
    }

    [TestCase("not json")]
    [TestCase("""{"version":2,"data":{"fingerprints":{}}}""")]
    [TestCase("""{"version":1,"data":{}}""")]
    [TestCase("""{"version":1,"data":{"fingerprints":{"abc":null}}}""")]
    public void FromBytes_RefusesAFileItCannotTrust(string json) =>
        AssertThat(SharedRecords.FromBytes(Encoding.UTF8.GetBytes(json))).IsNull();
}

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using SabberStoneCore.Model.Snapshots;

// Fork-only pin: upstream's recorded snapshot and definition bytes (its goldens and engine proofs) carry upstream's type IDs.
// The fork's own serialized types (SnapshotSchema.ForkExtensions) must sit after every upstream ID, never inside them.
internal static class ForkSnapshotSchemaProof
{
    // The complete Types table of upstream SoloStone 0.4.0 (00be401): ids 0..497, "<id>:<FullName>" lines, SHA-256.
    private const int UpstreamTypeCount = 498;
    private const string UpstreamIdsHash = "9c125f9b338a3db2713b1ae0f9c893a6624118ed544be4f97b7a1f64f5385cff";

    [GroupProof("fork-snapshot-schema-ids")]
    internal static void Run()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var types = (Type[])typeof(SnapshotSchema).GetField("Types", flags).GetValue(null);
        var fork = (Type[])typeof(SnapshotSchema).GetField("ForkExtensions", flags).GetValue(null);
        Core2026Proof.Check(fork.Length > 0 && fork.All(type => type != null) && fork.Distinct().Count() == fork.Length,
            "every fork snapshot extension resolves to one distinct type");
        string upstream = string.Join("\n", types.Take(UpstreamTypeCount).Select((type, id) => id + ":" + type.FullName));
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(upstream))).ToLowerInvariant();
        Core2026Proof.Check(types.Length >= UpstreamTypeCount + fork.Length && hash == UpstreamIdsHash,
            "snapshot type IDs 0.." + (UpstreamTypeCount - 1) + " are exactly upstream 0.4.0's");
        Core2026Proof.Check(types.Skip(types.Length - fork.Length).SequenceEqual(fork),
            "the fork's serialized types are the last snapshot type IDs, in ForkExtensions order");
        Console.WriteLine("PASS fork snapshot schema IDs: upstream 0.4.0 mapping intact; " + fork.Length + " fork types appended last");
    }
}

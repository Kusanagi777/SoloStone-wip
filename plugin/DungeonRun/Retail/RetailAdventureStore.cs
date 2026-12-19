using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

// retail-adventures.xml (design 5.2, plan Task 6): one file per profile holding each retail adventure's run in progress and
// progress. The client's own save data is never written: the driver answers its keys from this file in memory only.

/// <summary>One adventure and mode's run (null when there is none) and progress.</summary>
public sealed class RetailAdventureRecord
{
    [XmlAttribute] public string Adventure;
    [XmlAttribute] public int Mode;
    public RetailRunState Run;
    public RetailProgress Progress = new RetailProgress();
}

[XmlRoot("RetailAdventures")]
public sealed class RetailAdventureSave
{
    public const int CurrentVersion = 1;
    [XmlAttribute] public int Version = CurrentVersion;
    public List<RetailAdventureRecord> Adventures = new List<RetailAdventureRecord>();
    /// <summary>Duels (docs/design/duels.md section 10): one record per mode, appended; absent from a file with no Duels run.</summary>
    public List<DuelsModeRecord> Duels = new List<DuelsModeRecord>();
    public bool ShouldSerializeDuels() => Duels != null && Duels.Count > 0;

    /// <summary>The Duels record of <paramref name="mode"/> (1 Heroic, 2 Casual), created when missing.</summary>
    public DuelsModeRecord DuelsFor(int mode)
    {
        if (Duels == null) Duels = new List<DuelsModeRecord>();
        var record = Duels.FirstOrDefault(d => d.Mode == mode);
        if (record == null) Duels.Add(record = new DuelsModeRecord { Mode = mode });
        if (record.Record == null) record.Record = new DuelsRecord();
        return record;
    }

    /// <summary>The record of (<paramref name="adventure"/>, <paramref name="mode"/>), created when missing.</summary>
    public RetailAdventureRecord For(string adventure, int mode)
    {
        var record = Adventures.FirstOrDefault(a => a.Adventure == adventure && a.Mode == mode);
        if (record == null) Adventures.Add(record = new RetailAdventureRecord { Adventure = adventure, Mode = mode });
        if (record.Progress == null) record.Progress = new RetailProgress();
        return record;
    }
}

internal static class RetailAdventureStore
{
    internal const string FileName = "retail-adventures.xml";
    private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(RetailAdventureSave));

    /// <summary>The profile's save: empty when there is no file; a newer version is refused and the file left untouched.</summary>
    internal static RetailAdventureSave Load(string profileDirectory)
    {
        string path = Path.Combine(profileDirectory, FileName);
        if (!File.Exists(path)) return new RetailAdventureSave();
        using (var stream = File.OpenRead(path))
        {
            var save = (RetailAdventureSave)Serializer.Deserialize(stream);
            if (save.Version < 1 || save.Version > RetailAdventureSave.CurrentVersion)
                throw new InvalidDataException($"{FileName}: version {save.Version}, expected 1 to {RetailAdventureSave.CurrentVersion}");
            foreach (var record in save.Adventures) if (record.Progress == null) record.Progress = new RetailProgress();
            return save;
        }
    }

    /// <summary>Writes the save: a temporary file first, then it replaces the file (as DungeonRunStore).</summary>
    internal static void Save(string profileDirectory, RetailAdventureSave save)
    {
        Directory.CreateDirectory(profileDirectory);
        string path = Path.Combine(profileDirectory, FileName);
        string temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Serializer.Serialize(stream, save);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }

    /// <summary>A deep copy through the file's serializer, so a failed change can be rolled back exactly.</summary>
    internal static RetailAdventureSave Clone(RetailAdventureSave save)
    {
        using (var stream = new MemoryStream())
        {
            Serializer.Serialize(stream, save);
            stream.Position = 0;
            return (RetailAdventureSave)Serializer.Deserialize(stream);
        }
    }

    /// <summary>Rolls <paramref name="target"/> back to <paramref name="snapshot"/> (a <see cref="Clone"/> taken before a change).</summary>
    internal static void Restore(RetailAdventureSave target, RetailAdventureSave snapshot)
    {
        target.Version = snapshot.Version;
        target.Adventures = snapshot.Adventures;
    }

    /// <summary>The save as the file would hold it (tests compare saves field by field through it).</summary>
    internal static string Text(RetailAdventureSave save)
    {
        using (var writer = new StringWriter())
        {
            Serializer.Serialize(writer, save);
            return writer.ToString();
        }
    }
}

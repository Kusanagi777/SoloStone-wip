using System;
using System.Collections.Generic;
using System.Linq;

// One row of the client's booster table (GameDbf.Booster), as NativeShop reads it. Client-free so ShopTests can build rows.
internal sealed class BoosterRow
{
    internal int Id;
    internal int? CardSetId;
    internal string StorePrefab;
}

// Runtime booster resolution for the Wild pack sets (Task W0.5). Nothing read from the client is committed: the ids found
// here are only registered for this process and logged.
internal static class BoosterResolution
{
    internal const string Found = "found", NoBooster = "no booster", NoStoreArt = "no store art", NoSetLink = "no set link",
        DuplicateBooster = "duplicate booster", SharedBooster = "shared booster";

    // One entry per planned set, in planned order. Booster is null only for "no set link" and "no booster".
    // - "no set link": the table has rows but none carries a card-set id, so no set can be linked to a booster.
    // - "no booster": no row names the set (an empty table included).
    // - A set named by several rows takes the lowest id that is not reserved, preferring a row with store art.
    // - "duplicate booster": the set's only rows use a reserved id (Legacy or a Standard type's booster).
    // - "shared booster": the chosen id is also another planned set's chosen id; every set on it gets this status.
    // - "no store art": the chosen row has an empty StorePrefab.
    internal static IReadOnlyList<(string Set, int? Booster, string Status)> Resolve(IEnumerable<BoosterRow> rows,
        IReadOnlyList<(string Name, int SetId)> planned, ISet<int> reserved)
    {
        if (rows == null) throw new ArgumentNullException(nameof(rows));
        if (planned == null) throw new ArgumentNullException(nameof(planned));
        if (reserved == null) throw new ArgumentNullException(nameof(reserved));
        var all = rows.Where(row => row != null).ToArray();
        if (all.Length > 0 && !all.Any(row => row.CardSetId.HasValue))
            return planned.Select(set => (set.Name, (int?)null, NoSetLink)).ToArray();
        var chosen = new BoosterRow[planned.Count];
        for (int i = 0; i < planned.Count; i++)
        {
            int setId = planned[i].SetId;
            chosen[i] = all.Where(row => row.CardSetId == setId)
                .OrderBy(row => reserved.Contains(row.Id) ? 1 : 0)
                .ThenBy(row => string.IsNullOrEmpty(row.StorePrefab) ? 1 : 0)
                .ThenBy(row => row.Id)
                .FirstOrDefault();
        }
        var uses = chosen.Where(row => row != null && !reserved.Contains(row.Id))
            .GroupBy(row => row.Id).ToDictionary(group => group.Key, group => group.Count());
        var result = new List<(string, int?, string)>(planned.Count);
        for (int i = 0; i < planned.Count; i++)
        {
            var row = chosen[i];
            string status = row == null ? NoBooster
                : reserved.Contains(row.Id) ? DuplicateBooster
                : uses[row.Id] > 1 ? SharedBooster
                : string.IsNullOrEmpty(row.StorePrefab) ? NoStoreArt
                : Found;
            result.Add((planned[i].Name, row?.Id, status));
        }
        return result;
    }

    // The FairPackRules.RegisterRuntimeBoosters map: the "found" entries only.
    internal static IReadOnlyDictionary<string, int> FoundMap(IEnumerable<(string Set, int? Booster, string Status)> resolved) =>
        resolved.Where(entry => entry.Status == Found).ToDictionary(entry => entry.Set, entry => entry.Booster.Value, StringComparer.Ordinal);

    internal static string LogLine((string Set, int? Booster, string Status) entry) =>
        "WILD_PACK " + entry.Set + " booster=" + (entry.Booster.HasValue ? entry.Booster.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "-")
        + " " + entry.Status;

    // The log line for a product the shop leaves out while it stays up: a pack keeps the WILD_PACK prefix and its type.
    internal static string NotShownLine(string productId, string packType, string reason) =>
        (packType != null ? "WILD_PACK " + packType + " " : "") + "not shown: " + productId + ": " + reason;

    // A pack product the shop may offer needs its booster record and the record's store art (StorePrefab).
    internal static string StoreArtProblem(int boosterId, bool recordFound, string storePrefab) =>
        recordFound && !string.IsNullOrEmpty(storePrefab) ? null : "booster " + boosterId + " store asset reference missing";
}

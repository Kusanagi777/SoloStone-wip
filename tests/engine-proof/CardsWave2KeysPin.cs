using System.Collections;
using System.Reflection;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Model;

// Every snapshot continuation key (a definition's callback) and task recipe key (a task type outside the engine's task
// namespaces) whose path a wave card or support row owns. A shared definition object takes the key of the first card the
// registry visits: earlier cards first, then wave by wave, by id (ContinuationRegistry). Within wave 2 a later batch whose card
// shares an object with an earlier batch's card and sorts before it renames that key, which saved snapshots hold (B7: RLK_042
// written as Legacy(SCH_427) moved SCH_427's key to CORE_RLK_042). This pin fails on any such move, on a wave key that appears
// or goes, and on a key of a wave-1 card (wave 1 has none). A batch that adds keys adds them here, with their owner.
internal static class CardsWave2KeysPin
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    internal static void Run()
    {
        var registry = typeof(Card).Assembly.GetType("SabberStoneCore.Model.Snapshots.ContinuationRegistry");
        var lazy = registry.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var instance = lazy.GetType().GetProperty("Value").GetValue(lazy);
        string[] Field(string name) => ((IDictionary)registry.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance))
            .Keys.Cast<string>().ToArray();
        static string Owner(string key) => key.StartsWith("card/", StringComparison.Ordinal) ? key.Substring(5, key.IndexOf('/', 5) - 5) : null;
        var actual = Field("_definitions").Select(k => (Kind: "key", Key: k)).Concat(Field("_recipes").Select(k => (Kind: "recipe", Key: k)))
            .Where(p => AddedCards.WaveOf(Owner(p.Key)) is 1 or 2)
            .Select(p => (p.Kind, Owner: Owner(p.Key), Path: p.Key.Substring(("card/" + Owner(p.Key) + "/v1/").Length)))
            .OrderBy(p => p.Owner, StringComparer.Ordinal).ThenBy(p => p.Kind, StringComparer.Ordinal).ThenBy(p => p.Path, StringComparer.Ordinal).ToArray();
        if (Environment.GetEnvironmentVariable("SOLOSTONE_WAVE2_KEYS_DUMP") == "1")
            foreach (var p in actual) Console.WriteLine($"        (\"{p.Kind}\", \"{p.Owner}\", \"{p.Path}\"),");
        Check(actual.All(p => AddedCards.WaveOf(p.Owner) == 2), "no key is a wave-1 card's: " + string.Join(",", actual.Where(p => AddedCards.WaveOf(p.Owner) != 2).Select(p => p.Owner).Distinct()));
        var expected = Pinned.OrderBy(p => p.Owner, StringComparer.Ordinal).ThenBy(p => p.Kind, StringComparer.Ordinal).ThenBy(p => p.Path, StringComparer.Ordinal).ToArray();
        var missing = expected.Except(actual).Select(p => p.Kind + " " + p.Owner + "/" + p.Path).ToArray();
        var extra = actual.Except(expected).Select(p => p.Kind + " " + p.Owner + "/" + p.Path).ToArray();
        Check(missing.Length == 0 && extra.Length == 0 && actual.Length == expected.Length,
            "wave-2 snapshot keys and owners are the pinned ones:\n  missing " + string.Join("\n  missing ", missing) + "\n  extra " + string.Join("\n  extra ", extra));
        Console.WriteLine($"PASS cards wave 2 key pin: {actual.Count(p => p.Kind == "key")} continuation keys and {actual.Count(p => p.Kind == "recipe")} task recipe keys "
            + $"of {actual.Select(p => p.Owner).Distinct().Count()} wave-2 owners, each where it was");
    }

    // (kind, owner, path under card/<owner>/v1/).
    private static readonly (string Kind, string Owner, string Path)[] Pinned =
    {
        // Upstream merge (0.7.0): these Classic copies take ClassicCardRules' powers, since 37.0 rewrote their originals.
        ("key", "VAN_DS1_184", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_function"),
        // 2026-12-20: Classic Mind Control Tech filters run shrines out of its pool (a FuncPlayablesTask after the include).
        ("key", "VAN_EX1_085", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/<Function>k__BackingField"),
        ("key", "VAN_EX1_085", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/2/<SelfConditions>k__BackingField/0/_function"),
        ("key", "VAN_EX1_085", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/3/_taskToDo/<Function>k__BackingField"),
        ("key", "AV_134", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "AV_285", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_func"),
        ("key", "AV_285", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_func"),
        ("key", "AV_291", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "AV_298", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "BAR_032", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "BAR_537", "<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "BAR_881", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "BT_202", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_tasks/2/_selfConditions/0/_function"),
        ("key", "BT_205", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_tasks/2/_selfConditions/0/_function"),
        ("key", "BT_213", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_selfConditions/0/_function"),
        ("key", "BT_253", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_func"),
        ("key", "BT_481", "<Power>k__BackingField/<PowerTask>k__BackingField/_task/_tasks/0/_function"),
        ("key", "BT_729", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "BT_732", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "BT_814", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "CORE_DMF_522", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "CORE_MAW_020", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "CORE_RLK_042", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "CORE_SCH_158", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_enchantmentCard/<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "CORE_SCH_312", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "CORE_WON_142", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "CS3_017", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "CS3_034", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "DEEP_003", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_function"),
        ("key", "DMF_056", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "DMF_071", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_func"),
        ("key", "DMF_110", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_selfConditions/0/_function"),
        ("key", "DMF_227", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "ETC_410", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_function"),
        ("key", "GDB_320", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "GDB_877", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_func"),
        ("key", "GDB_883", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_resolve"),
        ("key", "JAM_002", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "JAM_028", "<HealthCostCondition>k__BackingField"),
        ("key", "MAW_028", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "MIS_100", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/<SelfConditions>k__BackingField/0/_function"),
        ("key", "MIS_705", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_tasks/1/_func"),
        ("key", "ONY_011", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "RLK_119", "<TargetingPredicate>k__BackingField"),
        ("key", "RLK_207", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_taskToDo/_enchantmentCard/<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "RLK_590", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "RLK_590", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_function"),
        ("key", "RLK_825", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_function"),
        ("key", "SCH_233", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_enchantmentCard/<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "SCH_270", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_enchantmentCard/<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "SCH_427", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "SCH_623", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "SCH_705", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "SW_040", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "SW_071", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "SW_086", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_selfConditions/0/_function"),
        ("key", "SW_090", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "SW_452", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "TID_075", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TOY_006", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TOY_500", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TOY_606", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_func"),
        ("key", "TOY_642", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_func"),
        ("key", "TOY_642", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TOY_644", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TOY_714", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/2/_selfConditions/0/_function"),
        ("key", "TOY_877", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TOY_883", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "TOY_895", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "TSC_935", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_func"),
        ("key", "TTN_080", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/<SelfConditions>k__BackingField/0/_function"),
        ("key", "TTN_754", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_enchantmentCard/<Power>k__BackingField/<DeathrattleTask>k__BackingField/_tasks/1/<Function>k__BackingField"),
        ("key", "TTN_835", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_function"),
        ("key", "TTN_854", "<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "VAC_430", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "VAC_436", "<Power>k__BackingField/<Trigger>k__BackingField/Condition/_function"),
        ("key", "VAN_EX1_005", "<TargetingPredicate>k__BackingField"),
        ("key", "VAN_EX1_103", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_selfConditions/0/_function"),
        ("key", "VAN_EX1_334", "<TargetingPredicate>k__BackingField"),
        ("key", "VAN_EX1_507", "<Power>k__BackingField/<Aura>k__BackingField/_auras/0/Condition/_function"),
        ("key", "VAN_EX1_507", "<Power>k__BackingField/<Aura>k__BackingField/_auras/1/Condition/_function"),
        ("key", "VAN_EX1_508", "<Power>k__BackingField/<Aura>k__BackingField/_auras/0/Condition/_function"),
        ("key", "VAN_EX1_508", "<Power>k__BackingField/<Aura>k__BackingField/_auras/1/Condition/_function"),
        ("key", "VAN_EX1_509", "<Power>k__BackingField/<Trigger>k__BackingField/Condition/_function"),
        ("key", "VAN_EX1_572", "<Power>k__BackingField/<Trigger>k__BackingField/SingleTask/_tasks/0/_func"),
        ("key", "VAN_EX1_622", "<TargetingPredicate>k__BackingField"),
        ("key", "WC_004", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_tasks/2/_selfConditions/0/_function"),
        ("key", "WON_052", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "WW_300", "<Power>k__BackingField/<Trigger>k__BackingField/SingleTask/_func"),
        ("key", "WW_336", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "WW_351", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_selfConditions/0/_function"),
        ("key", "WW_351", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/4/_selfConditions/0/_function"),
        ("key", "WW_366", "<Power>k__BackingField/<Aura>k__BackingField/_costFunction"),
        ("key", "WW_406", "<Power>k__BackingField/<PowerTask>k__BackingField/_resolve"),
        ("key", "WW_427", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/0/_func"),
        ("key", "WW_435", "<Power>k__BackingField/<Aura>k__BackingField/Condition/_function"),
        ("key", "WW_807", "<Power>k__BackingField/<DeathrattleTask>k__BackingField/_tasks/0/_tasks/1/_selfConditions/0/_function"),
        ("key", "WW_818", "<Power>k__BackingField/<PowerTask>k__BackingField/_taskTodo/_func"),
        ("key", "WW_826", "<Power>k__BackingField/<PowerTask>k__BackingField/_func"),
        ("key", "YOD_043", "<Power>k__BackingField/<PowerTask>k__BackingField/_tasks/1/_selfConditions/0/_function"),
    };
}

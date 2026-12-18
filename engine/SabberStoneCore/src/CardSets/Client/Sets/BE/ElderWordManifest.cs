using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class ElderWordManifest
    {
        internal const int DbfId = 130403;
        internal static void Configure(Card card)
        {
            card.Implemented=true;
            card.ExcludeFromLegacyRandomPools=true;
            card.Power = new Power { PowerTask = new CustomTask((g,c,s,t,k) => {
                Payload.Process(g,c,s,t,k);
                RepeatRules.GrantPayload(c,(IPlayable)s,"BE_222e");
            }) };
        }
        // 37.0.2: one 5/5 Voidwing -> two 3/4 Voidwings (the token's stats are RetailBalance entries).
        internal static readonly ISimpleTask Payload = new SummonTask("BE_222t", 2);
        internal static void ConfigurePayload(Card card) { card.Implemented=true; card.Power=new Power { PowerTask=Payload }; }
    }
}

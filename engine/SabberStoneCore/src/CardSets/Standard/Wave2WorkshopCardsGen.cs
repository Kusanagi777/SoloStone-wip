using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B9 (CardSets.Client.AddedCards.Wave2), part 2: Whizbang's Workshop with its mini-set. Each card is
    /// written from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a
    /// card whose script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>.
    /// Discover and random generation use the legacy DiscoverTask, RandomCardTask and RandomMinionTask (and LOE_029's scripted
    /// Discover), which need no offline pool declaration and apply the run generation filter. Crafter's Aura is a timed Aura spell
    /// (AuraSpellRules, TIME_700's shape). Red Card's Dormant timer borrows JAIL_997e3, Demonic Confinement's condition row: the
    /// export has none for it. The enchantments are rows of the wave (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2WorkshopCardsGen
    {
        // SCH_609 (SurvivalOfTheFittest)'s body: the enchantment on every minion in your hand, deck and battlefield.
        private static ISimpleTask BuffEveryMinion(string enchantment) => new CustomTask((g, c, s, t, stack) => {
            foreach (var minion in c.HandZone.Concat(c.DeckZone).Concat(c.BoardZone.GetAll()).OfType<Minion>().ToArray())
                Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, minion);
        });

        // GVG_014 (DungeonRunEncounters.Voljin) with the enchantment row named: the two minions swap Health.
        private static ISimpleTask SwapHealth(string enchantment) => new CustomTask((g, c, s, t, stack) => {
            if (!(s is Minion me) || !(t is Minion other) || ReferenceEquals(me, other) || me.Zone?.Type != Zone.PLAY || other.Zone?.Type != Zone.PLAY) return;
            int mine = me.Health, theirs = other.Health;
            Card swapped = Cards.FromId(enchantment);
            Generic.AddEnchantmentBlock(g, swapped, me, me, theirs);
            Generic.AddEnchantmentBlock(g, swapped, me, other, mine);
        });

        // JAIL_997 (DemonicConfinement)'s Dormant branch for any minion, with the condition row and the number of turns named.
        private static ISimpleTask MakeDormant(string condition, int turns) => new CustomTask((g, c, s, t, stack) => {
            if (!(t is Minion minion) || minion.Zone != minion.Controller.BoardZone || minion.Untouchable
                || minion.ToBeDestroyed || minion.Health <= 0) return;
            DormantRules.Make(minion, turns, condition, s);
        });

        // EDR_255 (RenewingFlames)'s selection, one hit: the lowest-Health enemy (random among ties), damaged by the minion itself
        // (no Spell Damage).
        private static ISimpleTask HitLowestEnemy(int amount) => new CustomTask((g, c, s, t, stack) => {
            var enemies = c.Opponent.BoardZone.Interactable.Where(m => !m.Untouchable).Cast<ICharacter>()
                .Append(c.Opponent.Hero).Where(e => !e.IsDead).ToArray();
            if (enemies.Length == 0) return;
            int health = enemies.Min(e => e.Health);
            var lowest = enemies.Where(e => e.Health == health).ToArray();
            var chosen = lowest[g.Random.Next(lowest.Length)];
            g.OnRandomHappened(true);
            new EffectContext(g, c.Id, s.Id).Damage(chosen.Id, amount);
        });

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // MIS_100 SPELL 4: GVG_011 with MIS_100e (any minion), destroyed when that leaves it no Health (TLC_820's GladeEcologist spell),
            // then CFM_752's BuffRandomMinion in your hand with MIS_100e1 (any minion)
            cards.Add("MIS_100", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("MIS_100e", EntityType.TARGET),
                    new ConditionTask(EntityType.TARGET, SelfCondition.IsHealth(0, RelaSign.LEQ)),
                    new FlagTask(true, new DestroyTask(EntityType.TARGET)),
                    ComplexTask.BuffRandomMinion(EntityType.HAND, "MIS_100e1"))
            }));
            // MIS_100e ENCHANTMENT: TLC_820 (GladeEcologist)'s negative stats with -5/-5
            cards.Add("MIS_100e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(-5), Effects.Health_N(-5))
            }));
            // MIS_100e1 ENCHANTMENT: CFM_752e's shape with +5/+5
            cards.Add("MIS_100e1", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(5))
            }));
            // MIS_314 MINION 5/6/3: CATA_723 (DrakeadonMongrel)'s Deathrattle summons, three 1-Cost minions as GVG_096's RandomMinionTask;
            // Rush from the row
            cards.Add("MIS_314", new CardDef(new Power
            {
                DeathrattleTask = new EnqueueTask(3, ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 1),
                    new SummonTask(SummonSide.DEATHRATTLE)))
            }));
            // MIS_705 SPELL 1: BOT_101's repeat with 5 random Taunt minions (RandomCardTask's tag filter), each made Temporary first
            // (BOT_568's TemporaryRules.Make)
            cards.Add("MIS_705", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.Create(
                    new RandomCardTask(CardType.MINION, CardClass.INVALID, gameTagFilter: new[] { GameTag.TAUNT }),
                    new CustomTask((g, c, s, t, stack) => {
                        foreach (var made in stack.Playables) TemporaryRules.Make(made);
                    }),
                    new AddStackTo(EntityType.HAND)), 5)
            }));
            // MIS_903 SPELL 4: draw 3; Combo: GVG_047's layout, draw 3 and EX1_617's random enemy minion destroyed
            cards.Add("MIS_903", new CardDef(new Power
            {
                PowerTask = new DrawTask(3),
                ComboTask = ComplexTask.Create(
                    new DrawTask(3),
                    ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS))
            }));
            // TOY_000 MINION 1/0/3: legacy UNG_928 (+2 Attack on the opponent's turn); Taunt from the row
            cards.Add("TOY_000", Legacy(cards, "UNG_928"));
            // TOY_006 MINION 1/1/1: LOE_029's scripted Discover with 2
            cards.Add("TOY_006", new CardDef(new Power
            {
                PowerTask = DungeonRun.DungeonRunEncounters.DiscoverScripted(card => card.Cost == 2)
            }));
            // TOY_028 MINION 2/0/3: TRL_092's Stealth for one turn, with JAIL_202 (Spiderling)'s hero aura on your turn with TOY_028e
            cards.Add("TOY_028", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HERO, "TOY_028e") { Condition = SelfCondition.IsMyTurn, Restless = true },
                Trigger = TriggerLibrary.OneTurnStealth
            }));
            // TOY_028e ENCHANTMENT: JAIL_202e with 2
            cards.Add("TOY_028e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2))
            }));
            // TOY_356 MINION 7/7/7: LOE_046's Deathrattle with 7; Rush from the row
            cards.Add("TOY_356", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ENEMIES),
                    new RandomTask(1, EntityType.STACK),
                    new DamageTask(7, EntityType.STACK))
            }));
            // TOY_381 MINION 2/2/3: AT_085 with 0
            cards.Add("TOY_381", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0))
            }));
            // TOY_500 SPELL 4: UNG_025's split with 10, over all minions (BOT_104's ALLMINIONS); Lifesteal and Overload from the row
            cards.Add("TOY_500", new CardDef(new Power
            {
                PowerTask = SplitHits.Inline(10, ComplexTask.DamageRandomTargets(1, EntityType.ALLMINIONS, 1), deathProcessing: false, spellDmg: true)
            }));
            // TOY_503 MINION 7/3/7: legacy BOT_224 (summon a copy of this); Taunt and Elusive from the row
            cards.Add("TOY_503", Legacy(cards, "BOT_224"));
            // TOY_514 SPELL 2: DAL_416's Discover, with a copy of the pick (GVG_028's CopyTask to the hand) after it
            cards.Add("TOY_514", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(CardType.SPELL, CardClass.ANOTHER_CLASS, afterDiscoverTask: new CopyTask(EntityType.TARGET, Zone.HAND))
            }));
            // TOY_516 MINION 3/3/2: ULD_253's copy of this as EX1_134's ComboTask; Rush from the row
            cards.Add("TOY_516", new CardDef(new Power
            {
                ComboTask = new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT)
            }));
            // TOY_517 MINION 3/2/3: legacy GIL_580 (draw a Rush minion); Poisonous from the row
            cards.Add("TOY_517", Legacy(cards, "GIL_580"));
            // TOY_605 SPELL 2: BOT_909's draw of 2 with Taunt minions
            cards.Add("TOY_605", new CardDef(new Power
            {
                PowerTask = ComplexTask.DrawFromDeck(2, SelfCondition.IsMinion, SelfCondition.HasTaunt)
            }));
            // TOY_606 MINION 6/4/8: JAIL_379 (SpireSecurity)'s split among enemy minions with 8, as TLC_249 (SizzlingCinder)'s
            // Deathrattle; Taunt from the row
            cards.Add("TOY_606", new CardDef(new Power
            {
                DeathrattleTask = SplitHits.Inline(8, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1), deathProcessing: false)
            }));
            // TOY_642 MINION 4/3/3: EDR_255's lowest-Health enemy, one hit of 3 from the minion, as CORE_RLK_657 (Underking)'s
            // Battlecry and Deathrattle; Lifesteal from the row
            cards.Add("TOY_642", new CardDef(new Power
            {
                PowerTask = HitLowestEnemy(3),
                DeathrattleTask = HitLowestEnemy(3)
            }));
            // TOY_644 SPELL 1: JAIL_997's Dormant branch for any minion, 2 turns, with JAIL_997e3 (borrowed: the export has no row of its
            // own)
            cards.Add("TOY_644", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = MakeDormant("JAIL_997e3", 2)
            }));
            // TOY_646 MINION 3/1/3: TRLA_167's Deathrattle (1 damage to all enemies); Lifesteal and Taunt from the row
            cards.Add("TOY_646", new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(1, EntityType.ENEMIES)
            }));
            // TOY_670 MINION 4/2/1: FP1_002's two Deathrattle summons with CORE_GVG_085 (the row's related card, dbf 69718)
            cards.Add("TOY_670", new CardDef(new Power
            {
                DeathrattleTask = new EnqueueTask(2, new SummonTask("CORE_GVG_085", SummonSide.DEATHRATTLE))
            }));
            // TOY_714 SPELL 3: TRL_127's repeat count, 1 damage to all enemy minions (EX1_259), again for each Dragon in your hand
            cards.Add("TOY_714", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.OP_MINIONS, true),
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new CountTask(EntityType.STACK),
                    new EnqueueNumberTask(new DamageTask(1, EntityType.OP_MINIONS, true)))
            }));
            // TOY_808 SPELL 7: TIME_700 (ChronologicalAura)'s timed Aura spell for 3 of your turns, its end-of-turn effect DAL_553's random
            // 6-Cost summon
            cards.Add("TOY_808", new CardDef()
            {
                Configure = card => AuraSpellRules.Declare(card, 3, AuraSpellClock.OwnerEnd, effect: ComplexTask.SummonRandomMinion(GameTag.COST, 6))
            });
            // TOY_877 SPELL 7: SCH_609's body with TOY_877e1
            cards.Add("TOY_877", new CardDef(new Power
            {
                PowerTask = BuffEveryMinion("TOY_877e1")
            }));
            // TOY_877e1 ENCHANTMENT: SCH_609e's shape with +2/+3
            cards.Add("TOY_877e1", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3))
            }));
            // TOY_883 SPELL 10: EX1_259's damage to all enemy minions with 3, and EX1_105's AdaptiveCostEffect (1 less per other card in
            // your hand) on a spell, as BRM_003
            cards.Add("TOY_883", new CardDef(new Power
            {
                PowerTask = new DamageTask(3, EntityType.OP_MINIONS, true),
                Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Count - 1)
            }));
            // TOY_895 MINION 4/4/1: GVG_014's Health swap with TOY_895e; Taunt from the row
            cards.Add("TOY_895", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                InfoCardId = "TOY_895e",
                PowerTask = SwapHealth("TOY_895e")
            }));
            // TOY_895e ENCHANTMENT: GVG_014a (the Health from its script tag)
            cards.Add("TOY_895e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.SetHealthScriptTag
            }));
            // TOY_908 MINION 5/5/5: GVG_110's two GVG_110t, as FP1_002's Deathrattle summons
            cards.Add("TOY_908", new CardDef(new Power
            {
                DeathrattleTask = new EnqueueTask(2, new SummonTask("GVG_110t", SummonSide.DEATHRATTLE))
            }));
        }
    }
}

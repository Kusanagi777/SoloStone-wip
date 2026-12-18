using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    public static class CombatRules
    {
        public const GameTag BonusRace = (GameTag)31360;
        public const GameTag BonusAmount = (GameTag)31361;
        public const GameTag DoubleRace = (GameTag)31362;
        public const GameTag OwnerTurnOnly = (GameTag)31364;
        public const GameTag IgnoreTauntAura = (GameTag)31365;
        public const GameTag Cleave = (GameTag)31366;
        public const GameTag ReplaceHeroDamage = (GameTag)31367;
        internal const GameTag DeathPasses = (GameTag)31368;
        internal const GameTag PreparationDepth = (GameTag)31369;
        public const GameTag HalveHeroDamage = (GameTag)31370;
        // Unnamed client tag. The card data puts it on Fyrakk the Blazing, Captain Crowley, Tortolla, The Great Dracorex, Razidir and
        // some spells and locations; its meaning is unknown and it is not fire immunity, so no rule reads it. Silence still clears it.
        public const GameTag Tag4128 = (GameTag)4128;
        public static bool IsInternalTag(GameTag tag) => (int)tag >= 31360 && (int)tag <= 31370;

        private static bool Active(Minion minion) => !minion.IsSilenced && !minion.Untouchable;
        public static bool IgnoresTaunt(ICharacter source) => IgnoresTaunt(source.Controller);
        public static bool IgnoresTaunt(Controller controller) => controller.BoardZone
            .Any(m => Active(m) && m[IgnoreTauntAura] > 0);

        // The client draws an enemy Taunt minion translucent when the opposing player entity carries IGNORE_TAUNT, so the
        // player tag mirrors IgnoresTaunt. Every aura update, so it flips in the block where the source enters or leaves.
        internal static void RefreshIgnoreTaunt(Game game)
        {
            foreach (var controller in new[] { game.Player1, game.Player2 })
            {
                int wanted = IgnoresTaunt(controller) ? 1 : 0;
                if (controller[GameTag.IGNORE_TAUNT] != wanted) controller[GameTag.IGNORE_TAUNT] = wanted;
            }
        }

        // A hero's Mega-Windfury may come from its weapon (LOOTA_821 Vorpal Dagger), as its Windfury does (Hero.HasWindfury).
        // DAL_742 Whirlwind Tempest (cards wave 4): its controller's minions with Windfury have Mega-Windfury while it is unsilenced.
        public static int AttackLimit(ICharacter source) => source[GameTag.MEGA_WINDFURY] > 0 || source is Hero hero && hero.WeaponHasMegaWindfury
            || source is Minion windfury && windfury.HasWindfury && WhirlwindTempest(windfury.Controller) ? 4 : (source.HasWindfury ? 2 : 1) + (Wave6Rules.MultiStrike(source) ? 1 : 0);

        private static bool WhirlwindTempest(Controller controller)
        {
            foreach (var minion in controller.BoardZone)
                if (minion.Card.Id == "DAL_742" && !minion.IsSilenced) return true;
            return false;
        }

        // A character a triggered or forced attack may involve: in play, not mortally wounded (0 or less Health), not pending
        // destroy, and not a permanent or a dormant minion. Retail skips such an attack: nothing is proposed and no attack trigger
        // fires (Advanced rulebook Rule 6: "Subsequent Phases of a Sequence will not run if a subject is required but is no longer
        // in play", "The subjects of combat are the attacker and defender"; Mass Hysteria: "When a minion that is next in queue to
        // attack has 0 or less Health, its attack gets skipped"; Swamp King Dred: its attack happens only if "the triggering minion
        // is still a minion and has not received lethal damage"). A minion lifted back above 0 Health by healing or a Health buff
        // before the check may fight again (Minion.ToBeDestroyed drops a rescued damage wound).
        public static bool CanFight(ICharacter x) =>
            x is Minion m ? m.Zone?.Type == Zone.PLAY && !m.Untouchable && !m.ToBeDestroyed && m.Health > 0
                : x is Hero h && ReferenceEquals(h.Controller.Hero, h) && !h.ToBeDestroyed && h.Health > 0;

        // Fyrakk the Blazing: "Immune to Fire spells." It is his text, not a tag, so silence switches it off.
        public static bool PreventsFire(CardType sourceType, int school, ICharacter target) =>
            sourceType == CardType.SPELL && school == 2
            && target is Minion minion && minion.Card.AssetId == CardSets.Client.Sets.FyrakkTheBlazing.DbfId && !minion.IsSilenced;

        internal static int Outgoing(IPlayable source, int damage)
        {
            if (damage <= 0) return damage;
            long addition = source[GameTag.OUTGOING_DAMAGE_ADJUSTMENT];
            long multiplier = Math.Max(1, source[GameTag.OUTGOING_DAMAGE_MULTIPLIER]);
            foreach (var provider in source.Controller.BoardZone)
            {
                if (!Active(provider) || provider[OwnerTurnOnly] > 0 && source.Game.CurrentPlayer != source.Controller) continue;
                if (provider[BonusRace] > 0 && source.Card.IsRace((Race)provider[BonusRace])) addition += provider[BonusAmount];
                if (provider[DoubleRace] > 0 && source.Card.IsRace((Race)provider[DoubleRace])) multiplier = Math.Min(int.MaxValue, multiplier * 2);
            }
            return (int)Math.Min(int.MaxValue, Math.Min(int.MaxValue, Math.Max(0L, damage + addition)) * multiplier);
        }

        // Bolf redirects the remaining hit in PREDAMAGE. Leave its amount intact, regardless of the minions' play order.
        // Otherwise Animated Armor caps the whole hit, including the portion absorbed by Armor.
        internal static int CapHeroDamage(Hero target, int damage)
        {
            if (target == null || damage <= 1) return damage;
            if (target.Weapon != null && target.Weapon[HalveHeroDamage] > 0)
                damage = (int)(((long)damage + 1) / 2);
            if (damage <= 1) return damage;
            var board = target.Controller.BoardZone;
            return board.AnyInteractable(m => m.Card.Id == "LOE_119" && !m.IsSilenced && !m.IsDead)
                && !board.AnyInteractable(m => m.Card.Id == "AT_124" && m.ActivatedTrigger?.IsActive == true) ? 1 : damage;
        }

        internal static bool ReplaceDamage(Hero target, int damage)
        {
            var weapon = target?.Weapon;
            if (damage <= 0 || weapon == null || weapon.Durability <= 0 || weapon[GameTag.SILENCED] != 0
                || weapon[ReplaceHeroDamage] == 0) return false;
            weapon.Damage++;
            return true;
        }

        /// <summary>
        /// TRL_535 Snapjaw Shellfighter (phase 6 F10): "Whenever an adjacent minion takes damage, this minion takes it instead."
        /// The active Shellfighter next to <paramref name="damaged"/> (the left one when both neighbours are), or null. Read by
        /// Character.TakeDamage for a hit on a minion in play before its own prevention (Divine Shield, Immune); the redirected
        /// hit is dealt with outgoingApplied, so it is not redirected again.
        /// </summary>
        internal static Minion Shellfighter(Minion damaged)
        {
            if (!(damaged.Zone is Model.Zones.BoardZone board) || damaged.Card.Id == ShellfighterId) return null;
            bool any = false;
            foreach (Minion m in board) if (m.Card.Id == ShellfighterId) { any = true; break; }
            if (!any) return null;
            foreach (Minion m in damaged.GetAdjacentMinions())
                if (m.Card.Id == ShellfighterId && Active(m) && !m.IsDormant && m.Zone == board) return m;
            return null;
        }

        private const string ShellfighterId = "TRL_535";

        internal static ICharacter[] CleaveTargets(ICharacter source, ICharacter target)
        {
            // A hero cleaves while its weapon has Cleave (phase 6 F3: GILA_500t3 Blunderbuss, "Also damages the minions next to
            // whomever your hero attacks"; upstream: Dungeon Run weapons).
            bool weaponCleave = source is Hero hero && hero.Weapon != null && hero.Weapon[Cleave] != 0 && hero.Weapon[GameTag.SILENCED] == 0;
            if (!(target is Minion defender) || (source[Cleave] == 0 || source[GameTag.SILENCED] > 0) && !weaponCleave)
                return Array.Empty<Minion>();
            var neighbours = defender.GetAdjacentMinions();
            // SC_022 Mutalisk: the enemy hero is hit too when the attacked minion lacks a neighbour
            if (source is Minion mutalisk && mutalisk.Card.CleavesToHero && neighbours.Length < 2)
                return neighbours.Cast<ICharacter>().Append(defender.Controller.Hero).ToArray();
            return neighbours;
        }
    }
}

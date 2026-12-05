using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Model.Events;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Small rules of cards wave 6, each keyed on a flag of the card (set in its script's Configure), never on a card id, so no existing
    /// card is touched: damage taken capped at 1, octuple damage to minions, and "after you use a Location".
    /// </summary>
    internal static class Wave6Rules
    {
        /// <summary>REV_011 / MAW_023 / REV_246 (and the Core copies): decks holding one of them track the cards copied from the opponent.</summary>
        internal static bool TracksOpponentCopies(string id) => id == "REV_011" || id == "CORE_REV_011" || id == "MAW_023" || id == "CORE_MAW_023"
            || id == "REV_246" || id == "CORE_REV_246";

        /// <summary>REV_011 The Harvester of Envy (and its Core copy): steals the original of a copied card, so copies record their original.</summary>
        internal static bool StealsCopyOriginals(string id) => id == "REV_011" || id == "CORE_REV_011";

        /// <summary>MAW_014 Prosecutor Mel'tranix: while its enchantment is on the controller, only the left-most and right-most cards of the hand can be played.</summary>
        internal static bool BlocksInnerHandCard(IPlayable card)
        {
            var controller = card.Controller;
            if (controller.AppliedEnchantments == null || card.Zone != controller.HandZone) return false;
            if (!controller.AppliedEnchantments.Any(e => e.Card.Id == "MAW_014e2")) return false;
            int at = card.ZonePosition;
            return at > 0 && at < controller.HandZone.Count - 1;
        }

        /// <summary>RLK_218 Silvermoon Arcanist: while its enchantment is on the controller, the controller's spells cannot target heroes.</summary>
        internal static bool SpellsCannotTargetHeroes(Controller controller) => controller.AppliedEnchantments?.Any(e => e.Card.Id == "RLK_218e3") == true;

        /// <summary>One-use cost rules whose enchantment row narrows the card they apply to: RLK_927e Blood Crusader (Paladin cards), RLK_570e4 Ghoulish Alchemist (Concoctions).</summary>
        internal static bool RuleFits(IPlayable source, int enchantmentId)
        {
            if (enchantmentId == 0 || source?.Game == null || !source.Game.IdEntityDic.TryGetValue(enchantmentId, out var row)) return true;
            switch (row.Card.Id)
            {
                case "RLK_927e": return source.Card.Class == CardClass.PALADIN;
                case "RLK_570e4": return source.Card[(GameTag)2500] == 1;
                default: return true;
            }
        }

        /// <summary>REV_337 Riot!: the minions of a controller with its enchantment cannot be reduced below 1 Health.</summary>
        internal static bool FloorsHealth(Minion minion) => minion.Controller.AppliedEnchantments?.Any(e => e.Card.Id == "REV_337e2") == true;

        /// <summary>The minion can only take 1 damage at a time (Draconic Delicacy), unless silenced.</summary>
        internal static bool CapsDamage(Minion minion) => minion.Card.CapsDamageTakenAtOne && !minion.IsSilenced;

        /// <summary>The damage a source deals to a target: octuple to minions when the source is a minion with the flag (Octo-masseuse).</summary>
        internal static int Outgoing(IPlayable source, ICharacter target, int damage)
        {
            if (damage > 0 && target is Minion && source is Minion m && m.Card.OctupleDamageToMinions && !m.IsSilenced)
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 8);
            // GDB_472 Talgath: undamaged enemy minions take double damage while an opposing Talgath is in play
            if (damage > 0 && target is Minion undamaged && undamaged.Damage == 0 && undamaged.Controller.Opponent.BoardZone.Any(m => m.Card.DoubleDamageToUndamaged && !m.IsSilenced && !m.IsDormant))
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // RLK_952 Enchanter: enemy minions take double damage during its controller's turn
            if (damage > 0 && target is Minion enemyOf && target.Game.CurrentPlayer == enemyOf.Controller.Opponent
                && enemyOf.Controller.Opponent.BoardZone.Any(m => m.Card.DoublesEnemyMinionDamageOnOwnTurn && !m.IsSilenced && !m.IsDormant))
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // SC_757 Hallucination: the copy takes double damage
            if (damage > 0 && target is Minion halluc && halluc.AppliedEnchantments?.Any(e => e.Card.Id == "SC_757e") == true)
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // TTN_726 Tar Slick: minions take double damage this turn (an enchantment on a player until the end of the turn)
            if (damage > 0 && target is Minion && DoubleMinionDamage(target.Game))
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // TOY_501 Shudderblock: the Battlecry that the enchantment triples cannot damage the enemy hero
            if (damage > 0 && target is Hero enemyHero && source is Minion bc && bc.Controller != enemyHero.Controller
                && (bc.Game.Resolution.Current.Kind == ResolutionKind.Battlecry || bc.Game.Resolution.Current.Kind == ResolutionKind.TaskResolution)
                && bc.Game.Resolution.Current.SourceId == bc.Id
                && bc.Controller.AppliedEnchantments?.Any(e => e.Card.Id == "TOY_501e") == true)
                damage = 0;
            return damage;
        }

        /// <summary>WW_333 Howdyfin: whenever the hand drops below 3 cards, each awake minion that reacts to it runs its effect at once (the hand has already changed).</summary>
        internal static void HandShrank(Controller controller, int before, int after)
        {
            if (after >= before || after >= 3 || controller.HandZone.ShrinkHold != 0) return;
            HandRecheck(controller);
        }

        /// <summary>WW_333 Howdyfin: also checked when it lands on the board and when a hold on the hand ends.</summary>
        internal static void HandRecheck(Controller controller)
        {
            if (controller.HandZone.Count >= 3) return;
            foreach (var minion in controller.BoardZone.ToArray())
                if (minion.Card.OnHandBelowThree != null && !minion.IsSilenced && !minion.IsDormant && !minion.ToBeDestroyed)
                    minion.Card.OnHandBelowThree.Process(controller.Game, controller, minion, null, new TaskStack());
        }

        /// <summary>Moves a hand card to another slot without the hand counting as shrunk in between.</summary>
        internal static void SlideInHand(Controller controller, IPlayable card, int position)
        {
            controller.HandZone.ShrinkHold++;
            try { controller.HandZone.Remove(card); controller.HandZone.Add(card, position); }
            finally { controller.HandZone.ShrinkHold--; }
        }

        /// <summary>AV_146 The Immovable Object: the hero holds it, so the damage it takes is halved.</summary>
        internal static bool HalvesHeroDamage(Hero hero) => hero.Weapon != null && hero.Weapon.Card.ImmovableObject && !hero.Weapon.ToBeDestroyed;

        /// <summary>AV_258 Bru'kan: at the start of its owner's turn the Invocation power swaps for a random other one of the four.</summary>
        internal static void RotateHeroPower(Controller controller)
        {
            var power = controller.Hero.HeroPower;
            if (power == null || !power.Card.RotatesEachTurn) return;
            // Cards wave 9: Reno, Lone Ranger's Handcannon swaps to one of its seven bullets (Wave9Rules.Bullets).
            string[] family = Wave9Rules.BulletFamily(power.Card.Id) ?? new[] { "AV_258pt", "AV_258p2", "AV_258pt3", "AV_258pt4" };
            var others = family.Where(id => id != power.Card.Id).ToList();
            controller.Game.OnRandomHappened(true);
            string next = others[controller.Game.Random.Next(others.Count)];
            new SabberStoneCore.Tasks.SimpleTasks.ReplaceHeroPower(Cards.FromId(next)).Process(controller.Game, controller, controller.Hero, null, new TaskStack { Playables = new System.Collections.Generic.List<IPlayable>() });
        }

        /// <summary>DRG_068 Living Dragonbreath: the minions of its controller cannot be Frozen.</summary>
        internal static bool CannotBeFrozen(Character c) =>
            c is Minion m && m.Controller?.BoardZone != null && m.Controller.BoardZone.Any(d => d.Card.PreventsFreezing && !d.IsSilenced && !d.IsDormant && !d.ToBeDestroyed);

        private static readonly string[] ShotPowers = { "DS1h_292", "DS1h_292_H1", "DS1h_292_H2", "DS1h_292_H3", "AT_132_HUNTER", "AT_132_HUNTER_H1", "DS1h_292_H1_AT_132", "DS1h_292_H3_AT_132" };

        /// <summary>DRG_253 / GVG_087 / SW_322e3: the Hunter's Steady Shot and Ballista Shot may also target any minion (not the own hero).</summary>
        internal static bool ShotCanTarget(HeroPower power, ICharacter target)
        {
            if (!(target is Minion) || System.Array.IndexOf(ShotPowers, power.Card.Id) < 0) return false;
            var c = power.Controller;
            bool active = c.BoardZone.Any(m => m.Card.HeroPowerTargetsMinions && !m.IsSilenced && !m.IsDormant && !m.ToBeDestroyed)
                || c.AppliedEnchantments?.Any(e => e.Card.Id == "SW_322e3") == true;
            return active && power.TargetingRequirements(target);
        }

        /// <summary>The minions a Hunter shot may be aimed at in addition to the enemy hero (empty without the rule).</summary>
        internal static System.Collections.Generic.IEnumerable<Character> ShotTargets(Controller c, HeroPower power) =>
            c.BoardZone.Concat(c.Opponent.BoardZone).Cast<Character>().Where(m => ShotCanTarget(power, m));

        /// <summary>The damage of the shot at a minion (Ballista Shot 3, Steady Shot 2).</summary>
        internal static bool ShootAt(HeroPower power, ICharacter target)
        {
            if (!ShotCanTarget(power, target)) return false;
            Generic.DamageCharFunc(power, target, power.Card.Id.Contains("AT_132") ? 3 : 2, false);
            return true;
        }

        /// <summary>TSC_006 Multi-Strike: the hero may attack one additional time this turn, but the second attack can only be at an enemy minion.</summary>
        internal static bool MultiStrike(ICharacter c) => c is Hero h && h.AppliedEnchantments?.Any(e => e.Card.Id == "TSC_006e2") == true;
        internal static bool SecondStrikeAtMinionsOnly(Character c) => c is Hero h && MultiStrike(h) && h.AttackLimit != int.MaxValue && h.NumAttacksThisTurn >= h.AttackLimit - 1;

        internal const GameTag YoinkUses = (GameTag)35974, YoinkOriginal = (GameTag)35975;

        /// <summary>BAR_323 Yoink!: the Discovered Hero Power swaps back after 2 uses.</summary>
        internal static void AfterHeroPowerUsed(Controller controller, HeroPower power)
        {
            if (power[YoinkUses] <= 0) return;
            int left = power[YoinkUses] - 1;
            power[YoinkUses] = left;
            if (left > 0) return;
            var original = Cards.FromAssetId(power[YoinkOriginal]);
            if (original == null) return;
            new SabberStoneCore.Tasks.SimpleTasks.ReplaceHeroPower(original).Process(controller.Game, controller, controller.Hero, null, new TaskStack { Playables = new System.Collections.Generic.List<IPlayable>() });
            controller.Hero.HeroPower.IsExhausted = true;
        }

        /// <summary>SCH_259 Sphere of Sapience: after the draw at the start of its owner's turn the equipped weapon reacts.</summary>
        internal static void AfterTurnStartDraw(Game game)
        {
            var weapon = game.CurrentPlayer.Hero.Weapon;
            if (weapon?.Card.AfterTurnStartDraw != null && !weapon.ToBeDestroyed) weapon.Card.AfterTurnStartDraw(weapon);
        }

        private static bool DoubleMinionDamage(Game game) =>
            game.Player1.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_726e") == true
            || game.Player2.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_726e") == true;

        /// <summary>
        /// ETC_382 Free Spirit / ETC_385 Groovy Cat: the Hero Power gains more Armor / Attack for the rest of the game (kept in the hero power's
        /// SCORE_VALUE_1 / SCORE_VALUE_2): after its effect the hero gains that much Armor, and that much Attack this turn.
        /// </summary>
        /// <returns>Whether any of these rules acted (the caller then processes the tasks they queued).</returns>
        internal static bool AfterHeroPowerEffect(Controller controller, HeroPower power, ICharacter target = null)
        {
            bool acted = false;
            // AV_115 Amplified Snowflurry: the next Hero Power also Freezes its target
            if (target != null && controller.AppliedEnchantments?.Any(e => e.Card.Id == "AV_115e5") == true) { target.IsFrozen = true; acted = true; }
            int armor = power[GameTag.SCORE_VALUE_1], attack = power[GameTag.SCORE_VALUE_2];
            if (armor > 0) { new SabberStoneCore.Tasks.SimpleTasks.ArmorTask(armor).Process(controller.Game, controller, power, null, new SabberStoneCore.Model.TaskStack()); acted = true; }
            if (attack > 0) { Generic.AddEnchantmentBlock(controller.Game, Cards.FromId("TTN_811e1"), power, controller.Hero, attack, 0, 0); acted = true; }
            return acted;
        }

        /// <summary>After a minion was Magnetized to a host: each friendly minion that reacts to it (Invent-o-matic).</summary>
        internal static void AfterMagnetized(Controller controller, Minion host)
        {
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterMagnetized?.Invoke(minion, host);
            }
        }

        /// <summary>After a friendly minion was Reborn: each other friendly minion that reacts to it (Auchenai Death-Speaker).</summary>
        internal static void AfterReborn(Minion reborn)
        {
            var controller = reborn.Controller;
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion == reborn || minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterReborn?.Invoke(minion, reborn);
            }
        }

        /// <summary>After the controller Discovered a card: each friendly minion that reacts to it (Rangari Scout).</summary>
        internal static void AfterDiscovered(Controller controller, IPlayable discovered)
        {
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterDiscovered?.Invoke(minion, discovered);
            }
        }

        /// <summary>GDB_873 Lucky Comet: the next Combo minion triggers its Combo twice (a controller enchantment that goes after that minion is played).</summary>
        internal static bool NextComboTwice(Controller controller) => controller.AppliedEnchantments?.Any(e => e.Card.Id == "GDB_873e") == true;

        /// <summary>After a Location of the controller was used: each of their minions that reacts to it.</summary>
        internal static void AfterLocationUsed(Controller controller, BoardObject location)
        {
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterLocationUsed?.Invoke(minion, location);
            }
        }
    }
}

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
namespace SabberStoneCore.Actions
{
    public static class SpellDamageRules
    {
        public static bool PreventsHealing(ICharacter target) => target is Hero
            && (target.Controller.Opponent.AppliedEnchantments?.Any(e => e.Card.Id == "TLC_250e") ?? false);

        public static int Bonus(IPlayable source) => source is Spell spell
            ? DamageArithmetic.Double(DamageArithmetic.Add(DamageArithmetic.Add(source.Controller.CurrentSpellPower, source[GameTag.SPELLPOWER]),
                SchoolBonus(spell)), spell.ReceveivesDoubleSpellDamage || DoublesBonus(spell.Controller) ? 1 : 0)
            : source.Controller.CurrentSpellPower;

        /// <summary>Cards wave 6 (TOY_807 Owlonius): "Your spells get double bonus from Spell Damage".</summary>
        private static bool DoublesBonus(Model.Entities.Controller controller) =>
            controller.BoardZone.Any(m => m.Card.Id == "TOY_807" && !m.IsSilenced && !m.Untouchable && !m.ToBeDestroyed);

        // School-specific Spell Damage ("Nature Spell Damage +3", BAR_048 Bru'kan): the minion's SPELLPOWER_NATURE value (its row
        // carries the text's number) adds to the controller's Nature spells only, as SPELLPOWER does to every spell (an awake minion
        // on the board; Silence clears it). Nature is spell school 4.
        public const GameTag SpellPowerNature = (GameTag)1948;
        /// <summary>Cards wave 6 (GDB_304e Heat of Saruun): Fire Spell Damage on a minion, as SPELLPOWER_NATURE is for Nature.</summary>
        public const GameTag SpellPowerFire = (GameTag)35211;
        private const int NatureSchool = 4, FireSchool = 2;
        public static int SchoolBonus(Spell spell)
        {
            // TSC_635 Radiance of Azshara: Fire Spell Damage +2 while it is awake on the board (the card's own rule)
            // (the legacy Fire spells of the Fire list count as Fire, a Dormant Radiance does not)
            if (spell[GameTag.SPELL_SCHOOL] == FireSchool || SabberStoneCore.CardSets.Client.Sets.ScorchingWinds.IsFireSpell(spell))
            {
                int fire = spell.Controller.BoardZone.Any(m => m.Card.Id == "TSC_635" && !m.IsSilenced && !m.Untouchable && !m.IsDormant) ? 2 : 0;
                // GDB_304 Saruun: "Fire Spell Damage +1" given to Elementals (cards wave 6)
                foreach (var minion in spell.Controller.BoardZone)
                    if (!minion.Untouchable && minion.NativeTags.ContainsKey(SpellPowerFire)) fire = DamageArithmetic.Add(fire, minion[SpellPowerFire]);
                return fire;
            }
            if (spell[GameTag.SPELL_SCHOOL] != NatureSchool) return 0;
            int bonus = 0;
            foreach (var minion in spell.Controller.BoardZone)
                if (!minion.Untouchable) bonus = DamageArithmetic.Add(bonus, minion[SpellPowerNature]);
            return bonus;
        }
        public static int Amount(IPlayable source, int amount) => DamageArithmetic.Double(DamageArithmetic.Add(amount, Bonus(source)),
            source.Controller.ControllerAuraEffects[GameTag.SPELLPOWER_DOUBLE]);
    }
}

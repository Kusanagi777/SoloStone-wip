using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

// Generic.ChangeEntity, a transform that changes the card type in place: the fresh entity keeps the changed card's owner, not the
// effect's controller (YOP_017 Shenanigans turns the opponent's drawn minion into a Bananas spell that stays in the opponent's
// hand). Pinned for a hand card and a deck card changed by the other side, and for the owner's own change.
internal static class CrossControllerTransformProof
{
    [GroupProof("cross-controller-transform")]
    internal static void TypeChangeKeepsOwner()
    {
        var game = ImbueProof.Make(CardClass.ROGUE);
        var me = game.Player1;
        var enemy = me.Opponent;
        var spell = Cards.FromId("EX1_014t"); // Bananas

        var held = Core2026Proof.Add(enemy, "CS2_182");
        int slot = held.ZonePosition, myHand = me.HandZone.Count;
        var changed = Generic.ChangeEntity(me, held, spell, true);
        Core2026Proof.Check(changed is Spell && changed.Card.Id == "EX1_014t" && changed.Id == held.Id && game.IdEntityDic[held.Id] == changed,
            "an enemy hand minion changed by my effect becomes a spell with the same entity id");
        Core2026Proof.Check(changed.Controller == enemy && enemy.HandZone.Contains(changed) && changed.ZonePosition == slot
            && !me.HandZone.Contains(changed) && me.HandZone.Count == myHand,
            "the changed card stays the enemy's, in its hand slot; my hand is unchanged");

        var deckCard = Entity.FromCard(enemy, Cards.FromId("CS2_182"), zone: enemy.DeckZone);
        var deckChanged = Generic.ChangeEntity(me, deckCard, spell, true);
        Core2026Proof.Check(deckChanged is Spell && deckChanged.Controller == enemy && enemy.DeckZone.Contains(deckChanged) && !me.DeckZone.Contains(deckChanged),
            "an enemy deck minion changed by my effect stays in the enemy's deck as the enemy's spell");

        var own = Core2026Proof.Add(me, "CS2_182");
        var ownChanged = Generic.ChangeEntity(me, own, spell, true);
        Core2026Proof.Check(ownChanged is Spell && ownChanged.Controller == me && me.HandZone.Contains(ownChanged), "my own change stays mine");
        Console.WriteLine("PASS cross-controller transform: a type-changing transform keeps the changed card's owner (hand, deck, own)");
    }
}

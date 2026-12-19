using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Model
{
    // GILA_900p Temporal Loop, Toki's Hero Power in the retail Monster Hunt: "Start your turn over." (owner 2026-12-05 Q5: the
    // whole game is restored as at the start of the player's turn after its draw, the same card drawn; random results re-roll;
    // usable once per turn, the restored state keeping the power spent).
    //
    // The baseline: at the turn's first settle point (TurnLoopRules.Settle after the end-turn action that started the turn, or
    // after a top-level MainBegin for the first turn: the state the turn-start draw left), when the current player holds the
    // power, no choice is open and the game is at a snapshot boundary, the game saves a snapshot. A turn whose start fails
    // these gets no baseline, and a power gained mid-turn (Toki's hero card) waits for the next turn (owner 2026-12-05 O8). It is runtime state
    // ([NonSerialized]: no snapshot schema change, and no snapshot nests the previous turn's), immutable and shared by exact
    // clones; a simulation clone (the AI's fair view) has none, so no bot ever sees the power playable. An in-place restore (a
    // Rewind, a Temporal Loop) keeps it.
    //
    // The restore: the power's own task only marks its owner (TurnLoopRules.Pending); the action completes, and at the next
    // snapshot boundary with no choice open the game restores the baseline in place through RestoreRewindBaseline (entity and
    // decision counters stay monotonic; the run's encounter, match ends and boss seat are kept), reseeds its RNG from the game
    // seed, the turn and the loop count (a counter carried across the restore), marks the power spent for the turn, and writes
    // one GAME_RESET block (the power as its source) exactly as a Rewind does, so the client replays it to the restored state.
    public partial class Game
    {
        /// <summary>The snapshot a Temporal Loop restores (taken at the start of <see cref="TurnLoopBaselineTurn"/>), or null.</summary>
        [field: NonSerialized] internal byte[] TurnLoopBaseline { get; private set; }

        /// <summary>The game turn <see cref="TurnLoopBaseline"/> was taken in (0: none).</summary>
        [field: NonSerialized] internal int TurnLoopBaselineTurn { get; private set; }

        /// <summary>The last game turn whose first settle point decided its baseline (taken or not).</summary>
        [field: NonSerialized] internal int TurnLoopCheckedTurn { get; private set; }

        /// <summary>Exact clones share the baseline (immutable bytes); simulation clones never get one.</summary>
        private void CopyTurnLoop(Game source, bool simulation)
        {
            if (simulation) return;
            TurnLoopBaseline = source.TurnLoopBaseline;
            TurnLoopBaselineTurn = source.TurnLoopBaselineTurn;
            TurnLoopCheckedTurn = source.TurnLoopCheckedTurn;
        }

        /// <summary>Keeps the three runtime fields across an in-place snapshot load (RestoreRewindBaseline).</summary>
        private (byte[], int, int) SaveTurnLoop() => (TurnLoopBaseline, TurnLoopBaselineTurn, TurnLoopCheckedTurn);
        private void LoadTurnLoop((byte[] Baseline, int Turn, int Checked) saved) =>
            (TurnLoopBaseline, TurnLoopBaselineTurn, TurnLoopCheckedTurn) = saved;

        /// <summary>
        /// At the turn's first settle point in MAIN_ACTION: takes the turn's baseline when the current player may loop; false when
        /// the turn has none (decided once per turn).
        /// </summary>
        internal bool TryTakeTurnLoopBaseline()
        {
            if (TurnLoopCheckedTurn == Turn) return TurnLoopBaseline != null && TurnLoopBaselineTurn == Turn;
            if (State != State.RUNNING || Step != Step.MAIN_ACTION) return false;
            TurnLoopCheckedTurn = Turn;
            if (RewindDisabled || Rewind != null || !Actions.TurnLoopRules.MayLoop(CurrentPlayer)
                || Player1.Choice != null || Player2.Choice != null || !IsSnapshotBoundary) return false;
            TurnLoopBaseline = SaveSnapshot();
            TurnLoopBaselineTurn = Turn;
            return true;
        }

        /// <summary>
        /// Restores this turn's baseline for <paramref name="c"/> (the power's owner; <paramref name="source"/> the power): the
        /// in-place restore, the reseed, the spent power and the GAME_RESET block. False (nothing changed) without a baseline of
        /// this turn.
        /// </summary>
        internal bool RestoreTurnLoop(Controller c, IPlayable source)
        {
            byte[] baseline = TurnLoopBaseline;
            int turn = TurnLoopBaselineTurn, controllerId = c.Id, sourceId = source?.Id ?? c.Hero.HeroPower.Id;
            if (baseline == null || turn != Turn) return false;
            int loops = c[Actions.TurnLoopRules.Loops] + 1;
            RestoreRewindBaseline(baseline);
            Random.SetSeed(Actions.TurnLoopRules.Reseed(Seed, turn, loops));
            c = ControllerById(controllerId);
            c[Actions.TurnLoopRules.Loops] = loops;
            c[Actions.TurnLoopRules.UsedTurn] = turn;
            if (Actions.TurnLoopRules.IsPower(c.Hero.HeroPower.Card)) c.Hero.HeroPower.IsExhausted = true;
            if (History)
            {
                int blockSource = IdEntityDic.ContainsKey(sourceId) ? sourceId : c.Hero.HeroPower.Id;
                PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.GAME_RESET, blockSource, "", -1, 0));
                PowerHistory.Add(PowerHistoryBuilder.ResetGame(this));
                foreach (var entity in IdEntityDic.Select(p => p.Value).OrderBy(e => e.Id))
                    PowerHistory.Add(PowerHistoryBuilder.FullEntity(entity, reset: true));
                PowerHistory.Add(PowerHistoryBuilder.BlockEnd());
            }
            return true;
        }
    }
}

namespace SabberStoneCore.Actions
{
    using SabberStoneCore.Model;

    /// <summary>GILA_900p Temporal Loop's rules (Game.TurnLoop.cs): who may loop, when the baseline is taken, the restore.</summary>
    public static class TurnLoopRules
    {
        /// <summary>Toki's Hero Power in the retail Monster Hunt.</summary>
        public const string PowerId = "GILA_900p";

        /// <summary>Owner decision 2026-12-17: upstream's Monster Hunt scripts its cards, Temporal Loop included
        /// (Rewind/TimeResetRules), so this fork turn loop takes no baselines. Owner decision 2026-12-19: where the fork's
        /// script wins again (CardSets.Client.Adventures.ForkWinsCards holds Temporal Loop), the fork loop is back on.</summary>
        public static bool Enabled = SabberStoneCore.CardSets.Client.Adventures.ForkWinsCards.Ids.Contains(PowerId);

        /// <summary>Whether <paramref name="card"/> is Temporal Loop.</summary>
        public static bool IsPower(Card card) => card != null && card.IsSameCardAs(Cards.FromId(PowerId));

        /// <summary>On a controller: the restores it made this game (the reseed's loop count, carried across each restore).</summary>
        public const GameTag Loops = (GameTag)34660;
        /// <summary>On a controller: the game turn it last restored (the power is spent for that turn).</summary>
        public const GameTag UsedTurn = (GameTag)34661;
        /// <summary>On a controller: 1 while its pressed Temporal Loop waits for the action to complete.</summary>
        public const GameTag Pending = (GameTag)34662;

        /// <summary>
        /// Owner 2026-12-05 O8: false, the power is usable only from a turn that began with it (the turn after the card), so on the turn
        /// Toki's hero card (GILA_900h2) is played it is not usable; true would also take a baseline while such a hero card is in
        /// the hand or deck, so a loop that turn restores the turn's start (undoing the hero card).
        /// </summary>
        public static bool BaselineForHeroCards = false;

        /// <summary>Whether <paramref name="c"/>'s turn needs a baseline: its Hero Power (or, with BaselineForHeroCards, a hero card it holds) is Temporal Loop.</summary>
        public static bool MayLoop(Controller c)
        {
            if (!Enabled || c?.Hero?.HeroPower == null) return false;
            if (IsPower(c.Hero.HeroPower.Card)) return true;
            if (!BaselineForHeroCards) return false;
            int dbf = Cards.FromId(PowerId).AssetId;
            return c.HandZone.Concat(c.DeckZone).Any(p => p.Card.Type == CardType.HERO && p.Card[GameTag.HERO_POWER] == dbf);
        }

        /// <summary>The power's availability: this turn's baseline exists, its owner acts and has not looped this turn.</summary>
        public static bool Usable(Controller c)
        {
            Game g = c?.Game;
            return g != null && g.TurnLoopBaseline != null && g.TurnLoopBaselineTurn == g.Turn && g.CurrentPlayer == c
                && c[UsedTurn] != g.Turn && c[Pending] == 0;
        }

        /// <summary>The power's task: marks its owner; the restore follows when the action completes (<see cref="Settle"/>).</summary>
        public static void Press(Controller c)
        {
            if (Usable(c)) c[Pending] = 1;
        }

        /// <summary>
        /// After a player action at depth 0 (Game.Process, Game.TryAnswer) and after a top-level MainBegin (the first turn): a
        /// pending loop is restored once the game is at a boundary with no choice open; then this turn's baseline is taken when due.
        /// </summary>
        public static void Settle(Game game)
        {
            if (game.State != State.RUNNING) return;
            for (int i = 0; i < 2 && (game.Player1[Pending] != 0 || game.Player2[Pending] != 0); i++)
            {
                Controller c = i == 0 ? game.Player1 : game.Player2;
                if (c[Pending] == 0) continue;
                if (game.Player1.Choice != null || game.Player2.Choice != null || game.Step != Step.MAIN_ACTION || !game.IsSnapshotBoundary) return;
                IPlayable source = c.Hero.HeroPower;
                c[Pending] = 0;
                if (game.RestoreTurnLoop(c, source)) return;
            }
            game.TryTakeTurnLoopBaseline();
        }

        /// <summary>The reseed after a restore: the game seed, the turn and the loop count (SetSeed mixes it).</summary>
        public static long Reseed(long seed, int turn, int loops) =>
            unchecked(seed ^ (0x632BE59BD9B4E019L * turn) ^ (-7046029254386353131L * loops));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Starships (cards wave 5, The Great Dark Beyond). When a player's first Starship Piece (STARSHIP_PIECE, tag 3568) dies in a game, a
    /// Starship (its class form, tag 3555) is summoned for them; it is Dormant-like ("Permanent": untouchable, never attacks, takes a board
    /// slot) and gains the stats and effects of every Starship Piece of that player that dies while it is being built. "If you're building
    /// a Starship" is true while such a Starship is on the player's board. On a later turn (any time in the main phase) the player may pay
    /// 5 Mana (less with "your next Starship launch costs (2) less") to launch it: it wakes up as a normal minion with the pieces'
    /// effects (each piece's enchantment row), and the pieces' "when this is launched" effects (and the Battlecries that "also trigger on
    /// launch") happen. After a launch the next Piece death builds a new Starship that carries nothing of the old one.
    /// Retail details the wiki does not give, and the reading taken:
    ///  - the stats a piece adds are the base Attack and Health of its card (buffs do not carry over), and a silenced piece adds nothing; a piece that dies with a full board adds nothing
    ///    (no Starship can be summoned) and one that dies while the Starship is being built always adds;
    ///  - a Starship needs at least one piece, so a Starship destroyed while being built takes its pieces with it;
    ///  - the launch is recorded as the same action as the Old Gods' ability (ActivateOldGodTask on the Starship), with no new task type;
    ///  - Launch costs 5 Mana at least 0; discounts are one pool ("Your next Starship launch costs (2) less" adds 2) consumed by the
    ///    next launch that costs Mana; the Exodar and Jim Raynor launch for free and do not touch it;
    ///  - Jim Raynor relaunches a new Starship of the hero's class form for every launch the player paid for (or got from the Exodar)
    ///    this game, built from the same pieces (stats and effects), launched for free; relaunches are not recorded again;
    ///  - Hellion, Siege Tank and Thor become their launched forms in the hand and deck once the player launched a Starship this game
    ///    (cards that enter the hand later too; cards that enter the deck later do not).
    /// State lives in tags (so snapshots and clones carry it): the Starship holds its pieces (card asset ids at 50000+i, count in 31460);
    /// the controller holds the discount (31461), the launch count (31462), the last launched Starship (31463) and the launch records
    /// (51000 + launch * 512: pieces, Attack, Health, then the piece asset ids).
    /// </summary>
    public static class StarshipRules
    {
        public const GameTag StarshipTag = (GameTag)3555;
        public const GameTag PieceTag = (GameTag)3568;
        internal const GameTag PieceCount = (GameTag)31460, Discount = (GameTag)31461, Launches = (GameTag)31462, LastShip = (GameTag)31463, Busy = (GameTag)31464;
        private const int PieceBase = 50000, RecordBase = 51000, RecordStride = 512, MaxPieces = 500, LaunchCost = 5, Header = 3;
        public const string TrackerId = "GDB_100e1", AssemblyId = "GDB_100e3";

        [ThreadStatic] private static bool _removing;
        /// <summary>True while Star Vulpera removes a Starship that is being built (the Dormant guard otherwise makes Destroy a no-op).</summary>
        internal static bool Removing => _removing;

        /// <summary>Destroys a Starship that is being built (Star Vulpera); every other destroy effect leaves it alone, as with Dormant minions.</summary>
        public static void Destroy(Minion ship)
        {
            _removing = true;
            try { ship.Destroy(); }
            finally { _removing = false; }
        }

        public static bool IsInternalTag(GameTag tag)
        {
            int n = (int)tag;
            return n >= 31460 && n <= 31464 || n >= PieceBase && n < 100000;
        }

        private sealed class Piece
        {
            internal string Enchantment;
            internal Action<Game, Controller, Minion> OnLaunch;
        }

        private static readonly Dictionary<string, Piece> Pieces = new Dictionary<string, Piece>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> LaunchedForms = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>A Starship Piece: its enchantment row (given to the Starship on launch) and what happens when it is launched.</summary>
        public static void DeclarePiece(string pieceId, string enchantmentId, Action<Game, Controller, Minion> onLaunch = null) =>
            Pieces[pieceId] = new Piece { Enchantment = enchantmentId, OnLaunch = onLaunch };

        /// <summary>A card that becomes its launched form once the player launched a Starship this game (Hellion, Siege Tank, Thor).</summary>
        public static void DeclareLaunchedForm(string id, string launched) => LaunchedForms[id] = launched;

        public static bool IsPiece(Card card) => card != null && card[PieceTag] == 1;
        public static bool IsShipCard(Card card) => card != null && card[StarshipTag] == 1;

        /// <summary>The Starship the player is building (null when none).</summary>
        public static Minion Building(Controller controller)
        {
            foreach (var m in controller.BoardZone)
                if (IsShipCard(m.Card) && m.IsDormant) return m;
            return null;
        }

        /// <summary>"If you're building a Starship".</summary>
        public static bool IsBuilding(Controller controller) => Building(controller) != null;

        public static int Launched(Controller controller) => controller[Launches];

        /// <summary>The Starship the player launched last (null when it left the board).</summary>
        public static Minion LastLaunched(Controller controller) =>
            controller.Game.IdEntityDic.TryGetValue(controller[LastShip], out var e) && e is Minion m && m.Zone == controller.BoardZone ? m : null;

        public static int NextLaunchCost(Controller controller) => Math.Max(0, LaunchCost - controller[Discount]);

        /// <summary>"Your next Starship launch costs (n) less."</summary>
        public static void DiscountNextLaunch(Controller controller, int amount) => controller[Discount] += amount;

        /// <summary>The cards of the pieces a Starship holds, in the order they died.</summary>
        public static List<Card> PiecesOf(IPlayable ship)
        {
            var list = new List<Card>();
            int n = ship[PieceCount];
            for (int i = 0; i < n; i++)
            {
                var card = Cards.FromAssetId(ship[(GameTag)(PieceBase + i)]);
                if (card != null) list.Add(card);
            }
            return list;
        }

        /// <summary>Star Vulpera may aim at an enemy Starship that is being built (a Dormant-like minion nothing else can target).</summary>
        internal static bool MayTarget(Card source, Minion target) => source.Id == "GDB_340" && IsShipCard(target.Card) && target.IsDormant;

        /// <summary>The enemy Starship being built joins the targets of Star Vulpera (the board listing leaves Dormant-like minions out).</summary>
        internal static Character[] WithShips(Controller controller, Character[] targets)
        {
            var ship = Building(controller.Opponent);
            return ship == null || Array.IndexOf(targets, ship) >= 0 ? targets : targets.Concat(new Character[] { ship }).ToArray();
        }

        internal static string ShipRow(Controller controller)
        {
            switch (controller.HeroClass)
            {
                case CardClass.DEATHKNIGHT: return "GDB_100t4";
                case CardClass.DEMONHUNTER: return "GDB_100t5";
                case CardClass.DRUID: return "GDB_100t6";
                case CardClass.HUNTER: return "GDB_100t7";
                case CardClass.ROGUE: return "GDB_100t8";
                case CardClass.WARLOCK: return "GDB_100t9";
                case CardClass.PALADIN:
                case CardClass.SHAMAN:
                case CardClass.WARRIOR: return "SC_999t";
                default: return "GDB_100t2";
            }
        }

        /// <summary>A friendly minion died (its controller's graveyard has it): a Starship Piece feeds the Starship.</summary>
        internal static void OnMinionDied(Minion dead)
        {
            if (!IsPiece(dead.Card)) return;
            var owner = dead.Controller;
            var card = dead.Card;
            // A silenced piece contributes nothing; a piece adds the base stats of its card (buffs are not carried over).
            if (dead.IsSilenced) return;
            int attack = Math.Max(0, card.ATK), health = Math.Max(0, card.Health);
            dead.Game.TaskQueue.Enqueue(new CustomTask((g, c, s, t, stack) => AddPiece(c, card, attack, health)), owner, dead, null,
                deathId: dead.Id, deathOrder: dead.OrderOfPlay);
        }

        private static Minion SummonShip(Controller controller, IEntity source, string row, int attack, int health)
        {
            if (controller.BoardZone.IsFull || health <= 0) return null;
            var ship = (Minion)Entity.FromCard(controller, Cards.FromId(row));
            ship.AttackDamage = attack;
            ship.BaseHealth = health;
            Generic.SummonBlock(controller.Game, ship, -1, source);
            return ship.Zone == controller.BoardZone ? ship : null;
        }

        private static void Stats(Minion ship, int attack, int health)
        {
            if (attack == 0 && health == 0) return;
            Generic.AddEnchantmentBlock(ship.Game, Cards.FromId(TrackerId), ship, ship, attack, health);
        }

        private static void AddPiece(Controller owner, Card piece, int attack, int health)
        {
            var ship = Building(owner);
            if (ship == null)
            {
                ship = SummonShip(owner, owner.Hero, ShipRow(owner), attack, health);
                if (ship == null) return;
                if (!DormantRules.Make(ship, null, AssemblyId, ship)) return;
            }
            else Stats(ship, attack, health);
            int n = ship[PieceCount];
            if (n >= MaxPieces) return;
            ship[(GameTag)(PieceBase + n)] = piece.AssetId;
            ship[PieceCount] = n + 1;
        }

        // ---- launching ---------------------------------------------------------------------------------------------------------

        public static bool CanLaunch(Controller owner, Minion ship)
        {
            var game = owner?.Game;
            return game != null && ship != null && IsShipCard(ship.Card) && ship.IsDormant && DormantRules.HasState(ship)
                && ship.Game == game && game.CurrentPlayer == owner && game.State == State.RUNNING
                && game.Step == Step.MAIN_ACTION && game.Player1.Choice == null && game.Player2.Choice == null
                && !game.Resolution.HasSuspendedEffect && ship.Controller == owner && ship.Zone == owner.BoardZone
                && game.IdEntityDic.TryGetValue(ship.Id, out var actual) && ReferenceEquals(ship, actual)
                && !ship.ToBeDestroyed && !ship.IsDead && ship[PieceCount] > 0
                && owner.RemainingMana >= NextLaunchCost(owner);
        }

        /// <summary>The player pays and launches the Starship (the player's action).</summary>
        public static bool Activate(Controller owner, Minion ship)
        {
            if (!CanLaunch(owner, ship)) return false;
            var game = owner.Game;
            game.Facts.AcceptPlayerAction(ship);
            owner.NumOptionsPlayedThisTurn++;
            int cost = NextLaunchCost(owner);
            int temporary = Math.Min(owner.TemporaryMana, cost);
            owner.TemporaryMana -= temporary;
            owner.UsedMana += cost - temporary;
            owner.TotalManaSpentThisGame += cost;
            owner[Discount] = 0;
            Launch(owner, ship, record: true);
            return true;
        }

        /// <summary>Launches the Starship that is being built without paying (the Exodar); false when there is none.</summary>
        public static Minion LaunchFree(Controller owner)
        {
            var ship = Building(owner);
            if (ship == null || ship[PieceCount] == 0) return null;
            Launch(owner, ship, record: true);
            return ship;
        }

        private static void Launch(Controller owner, Minion ship, bool record)
        {
            var game = owner.Game;
            var pieces = PiecesOf(ship);
            if (record) Record(owner, ship, pieces);
            owner[LastShip] = ship.Id;
            Run(game, owner, ship, () =>
            {
                if (game.History) game.PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.POWER, ship.Id, "", 0, 0));
                try
                {
                    DormantRules.Awaken(ship);
                    foreach (var piece in pieces)
                        if (Pieces.TryGetValue(piece.Id, out var def) && def.Enchantment != null)
                            Generic.AddEnchantmentBlock(game, Cards.FromId(def.Enchantment), ship, ship);
                    // Keywords that came with the enchantments (Rush, Charge, Windfury) decide whether the new minion may attack.
                    BoardZone_Initialise(ship);
                    foreach (var piece in pieces)
                        if (Pieces.TryGetValue(piece.Id, out var def) && def.OnLaunch != null && ship.Zone == owner.BoardZone && !ship.ToBeDestroyed)
                            def.OnLaunch(game, owner, ship);
                    TransformHeld(owner);
                }
                finally { if (game.History) game.PowerHistory.Add(PowerHistoryBuilder.BlockEnd()); }
            });
        }

        private static void BoardZone_Initialise(Minion ship) => Model.Zones.BoardZone.InitialiseMinion(ship);

        private static void Run(Game game, Controller owner, Minion ship, Action body)
        {
            using var resolution = game.Resolution.Sequence(Model.Events.ResolutionKind.EffectResolution, game, ship);
            game.TaskQueue.StartEvent();
            body();
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            do { game.DeathProcessingAndAuraUpdate(); }
            while (game.SummonedMinions.Count != 0 || game.DeadMinions.Count != 0 || game.DeadBoardObjects.Count != 0);
        }

        private static void Record(Controller owner, Minion ship, List<Card> pieces)
        {
            int k = owner[Launches];
            int at = RecordBase + k * RecordStride;
            owner[(GameTag)at] = pieces.Count;
            owner[(GameTag)(at + 1)] = ship.AttackDamage;
            owner[(GameTag)(at + 2)] = ship.BaseHealth;
            for (int i = 0; i < pieces.Count; i++) owner[(GameTag)(at + Header + i)] = pieces[i].AssetId;
            owner[Launches] = k + 1;
        }

        /// <summary>Jim Raynor: every Starship launched this game is launched again, built from the same pieces, for free.</summary>
        public static void Relaunch(Controller owner, IEntity source)
        {
            int launches = owner[Launches];
            for (int k = 0; k < launches; k++)
            {
                int at = RecordBase + k * RecordStride;
                int count = owner[(GameTag)at];
                var ship = SummonShip(owner, source, ShipRow(owner), owner[(GameTag)(at + 1)], owner[(GameTag)(at + 2)]);
                if (ship == null) return;
                if (!DormantRules.Make(ship, null, AssemblyId, ship)) return;
                for (int i = 0; i < count; i++) ship[(GameTag)(PieceBase + i)] = owner[(GameTag)(at + Header + i)];
                ship[PieceCount] = count;
                Launch(owner, ship, record: false);
            }
        }

        // ---- Hellion, Siege Tank, Thor -------------------------------------------------------------------------------------------

        private static void TransformHeld(Controller owner)
        {
            foreach (var card in owner.HandZone.ToArray())
                if (card.Zone == owner.HandZone && LaunchedForms.TryGetValue(card.Card.Id, out var id)) HandProgressRules.UpgradeTo(card, Cards.FromId(id));
            foreach (var card in owner.DeckZone.ToArray())
                if (card.Zone == owner.DeckZone && LaunchedForms.TryGetValue(card.Card.Id, out var id)) Generic.ChangeEntityBlock(owner, card, Cards.FromId(id), false);
        }

        /// <summary>A card entered the hand: after a launch it is already in its launched form.</summary>
        internal static void OnHandEntered(Controller owner, IPlayable card)
        {
            if (LaunchedForms.Count == 0 || card == null || owner[Launches] == 0 || owner[Busy] != 0) return;
            if (card.Zone == owner.HandZone && LaunchedForms.TryGetValue(card.Card.Id, out var id)) HandProgressRules.UpgradeTo(card, Cards.FromId(id));
        }
    }
}

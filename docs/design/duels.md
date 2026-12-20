# Duels (offline)

Duels was Hearthstone's run mode from patch 18.6 (Scholomance Academy, 2020) until its retirement in patch 29.2 (April 2024).
SoloStone rebuilds its final season (Showdown in the Badlands, the client's PVPDR season 59 on adventure 911) as an offline mode:
the same run, the same heroes, Hero Powers and treasures, and AI opponents in place of other players. This file is the rule
set as implemented. Sources: the research notes (`research/duels/duels-rules.md`, `duels-data.json`, outside the repository),
the client's own tables (`data/dungeon-run/reference/client-tables.json`: `PVPDR_SEASON`, `ADVENTURE_GUEST_HEROES`,
`ADVENTURE_HERO_POWER` and `ADVENTURE_LOADOUT_TREASURES` of adventure 911) and the card definitions of the 37.0 client (build
254477). Where the sources disagree or say nothing, the reading chosen here says so and why.

## 1. The run

| Rule | Value | Source |
|---|---|---|
| End | 12 wins, or 3 losses | `PVPDR_SEASON` row 59 (`maxWins` 12, `maxLosses` 3) |
| A tie | counts as a loss | SoloStone reading (retail counted a draw as neither; an offline run needs every game decided, and the retail adventures here already count a tie as a loss) |
| Who goes first | the player, and the opponent gets The Coin | the run modes' rule (`DungeonRunSetup.Configure`, design R9); retail flipped a coin, a known deviation |
| Turn limit | the engine's run cap (`RunMatchPlan.TurnCap`, 100); reaching it counts as a loss | as the other run modes |

A run is: pick a hero, pick one of its three Hero Powers, pick one of its Signature Treasures, build a 15-card starting deck,
then play games. After each game (won or lost) the player picks one offer (section 4) and the next game starts against a new
opponent with the same record (section 7).

## 2. Hero, Hero Power, Signature Treasure

- **Hero.** The player is offered 3 heroes, drawn without repetition from the playable roster (section 9), seeded by the run.
  Retail offered every unlocked hero; SoloStone has no unlocks, and three keeps the choice a choice. The client's
  `maxHeroesDrafted` (6 in season 59) is the number of heroes a retail player could carry between runs, not an offer size.
- **Hero Power.** Every implemented power of the hero (three for most heroes), in the client's `sortOrder`.
- **Signature Treasure.** Every implemented Signature Treasure of the hero (six in the client's loadout table), in `sortOrder`.
  The chosen one is added to the starting deck. The dual-class Signature Treasures (Su Leadfoot, Britz Blazebucket, ...) are
  offered to each hero the client's table lists them for.
- **Health.** A hero starts each game with 20 Health (the PVPDR hero cards' printed Health) plus 5 for each game already played
  in the run, at most 30. Retail's "+5 max Health per game" is the research's [H] point; the cap of 30 is a SoloStone reading
  (no source states a final value, and a 70-Health hero at 12-2 would end no game). The opponent uses the same formula on its
  own record, which is the player's (section 7).

## 3. The starting deck

- 15 cards from the player's own collection, **one copy of each** (retail Duels), plus the Signature Treasure: 16 cards.
- A card may be in it when it is collectible, implemented, of the hero's class (either class of a dual-class hero) or neutral,
  in the card pool (section 6), not on the deckbuilding ban list, not a hero card, and admitted for the run player
  (`DungeonRunAdmission`, Player scope). Death Knight cards need a Death Knight hero (none is playable yet, section 9).
- Retail let a player keep a saved Duels deck; SoloStone builds the 15 cards at the run start, through the Build Deck editor of
  the Dungeon Run (HANDOFF 3.6), with the copy limit at 1. Where the editor cannot open, the menu offers a suggested deck
  instead: 15 different owned pool cards drawn by rarity weight (HANDOFF 3.18).

## 4. Offers after each game

One offer after every game, won or lost, by the number of games played so far (the run's 1st game is game 1):

| After game | Offer |
|---|---|
| 1 | Passive Treasure, pool 1 |
| 2 | Passive Treasure, pool 2 |
| 3, 9, 13 | Active Treasure, pool 1 |
| 7, 11 | Active Treasure, pool 2 |
| 4, 5, 6, 8, 10, 12, 14 | Bucket (section 5) |

**Why this schedule.** The research holds two schedules: Blizzard's own developer post (passives after games 1 and 2;
actives from pool 1 after 3, 9 and 13 and from pool 2 after 7 and 11) and the wiki (passives after rounds 1 and 3; actives
after 2, 4, 5, 7, 9, 11 and 13). The wiki's own text is inconsistent (seven active offers against its own maximum of five),
while the developer post fits both stated maxima exactly: 2 passives and 5 actives. SoloStone takes the developer post. A run
never sees an offer after its last game (a 12th win or a 3rd loss ends it), so at most 14 games are played.

- A treasure offer shows 3 different treasures the player does not hold yet, drawn from the offer's pool without weights.
- **Ultra Rare.** On a pool-2 offer, each of the three options is replaced, with a 1% chance, by an option of the pool's Ultra
  Rare list (the research's [H] 1%; per option is the SoloStone reading of "each Pool 2 offer has 1% chance").
- **Passive Treasures** act for the rest of the run, in every game (`RunMatchPlan.PlayerTreasures`). At most 2 a run.
- **Active Treasures** are shuffled into the run deck (they are cards). At most 5 a run.
- An offer is always taken: there is no skip (the run playmat's crates have no skip; retail allowed skipping a bucket, a
  known deviation).

## 5. Buckets

A bucket offer shows **3 buckets of 3 cards**; the player adds one bucket's three cards to the deck.

- **Size.** 3 cards (the research's recollection; no source states another number). The deck grows from 16 by 3 per bucket
  and 1 per Active Treasure: at most 16 + 7 x 3 + 5 = 42 cards after the 14th game.
- **Cards.** A bucket draws from the card pool (section 6) for the hero's classes and neutral, minus both ban lists, admitted for
  the run player. No bucket holds a card twice; a bucket never offers a card that would put a second copy of a Legendary or a
  third copy of any other card in the deck. The three buckets of one offer share no card.
- **Themes.** Each bucket has a theme: a filter (a minion type, a keyword, a spell school, spells, weapons, or a cost band) and
  a title, the theme's name, shown as the crate's label. Themes come from `data/duels/duels-v1.json`: one list per class, plus
  the themes the chosen Hero Power favours (each power names one or two; Secret Studies favours Secrets). The **left and right
  buckets** are the designer buckets: two different themes drawn from the class list and the power's themes, the power's
  themes at double weight. The **middle bucket** is the smart bucket: retail drew it from play data (pair synergy and win
  rate), which SoloStone does not have; its stand-in takes the theme the current deck matches most (each theme scored by the
  deck cards it matches, ties broken by the run's seed), skips the two designer themes, and fills the curve: each card is
  weighted by how far its Cost's share of the deck is below an even curve over 1-7+.
- **Rarity weights.** Each card's draw weight is 4 (Common or Free), 3 (Rare), 2 (Epic) or 1 (Legendary), times the smart
  bucket's curve weight. Retail's weights are not in any source; these keep a Legendary in roughly one bucket in four.
- A theme with fewer than 3 legal cards is not drawn; if no theme can fill a bucket, the bucket is untitled ("Assorted") and
  draws from the whole pool.

## 6. Card pool and ban lists

- **Sets.** The final season's: every Wild set up to and including Showdown in the Badlands (`WILD_WEST`): Core, Classic
  (`EXPERT1`), Hall of Fame, Legacy, and the sets from Curse of Naxxramas to Showdown in the Badlands as `data/formats/wild-v1.json`
  lists them (Demon Hunter Initiate and Path of Arthas included). Later sets (Whizbang's Workshop, Perils in Paradise, The
  Great Dark Beyond, Caverns of Time and the rest) are out. Retail cut the pool down further for buckets in November 2023 (many
  Descent of Dragons, Badlands and Galakrond cards); that list is not in any source, so SoloStone does not apply it.
- **Deckbuilding ban list** (starting deck and buckets): the 62 cards of the research's complete list, by name, in
  `duels-v1.json` `bans.deckbuilding`.
- **Bucket and generation ban list**: the research's (truncated) list, in `bans.buckets`: kept out of buckets and out of every
  random generation in a Duels game (`RunMatchPlan.ExcludedGenerated`). The rest of retail's list is unknown.
- In a game, random generation (Discover, random cards) draws from the engine's combined Wild pool (`RunMatchPlan.CombinedPools`)
  minus the run's admission list and the generation bans. Retail limited generation to the season's original sets; SoloStone
  does not keep a separate pool (a known deviation).

## 7. Opponents

Retail matched players by record (wins and losses), ignoring class and deck. SoloStone builds the opponent:

- **Who.** A hero drawn uniformly from the playable roster (the player's hero included: mirrors happened in retail), a Hero
  Power and a Signature Treasure of that hero, each uniform. Drawn from the run seed and the game number, stored with the run,
  so a restart meets the same opponent.
- **Deck.** Built by the same draft: 15 different cards from the card pool (not a collection), drawn like a bucket of the
  hero's class themes, then one simulated offer per game the opponent has played. Its record is the player's (the same wins
  and losses), so it has played as many games and taken as many offers: a passive after its games 1 and 2, an active after 3,
  7, 9, 11 and 13, a bucket after the others. The simulated player takes the smart bucket, and a uniform treasure of each offer.
- **Health** as the player's (section 2), on its own games played, which are the player's.
- **Treasures.** Its passives act for it in the game (`RunMatchPlan.BossTreasures`); its actives are in its deck.
- **Pilot.** The fair AI (`DungeonRunBossPilot`, the boss pilot of the Dungeon Run) with the deck plan derived from the deck
  and an archetype from its average Cost: below 3.2 aggro, below 4.2 midrange, else control. It sees no hidden card.

## 8. Heroic and Casual

Two modes, one rule set. Heroic and Casual each keep their own saved run and their own record: Heroic is mode 1, Casual mode 2
(retail's split, which was about entry fees, matchmaking pools and rewards). Both end at 12 wins or 3 losses. There is no
economy: no entry fee, no gold, no packs, no rewards. The record kept is, per mode, the runs finished, the best wins, the
12-win runs and the last 10 runs' results (hero, wins, losses).

## 9. The playable roster

The client's season-59 roster is 20 heroes (adventure 911's `ADVENTURE_GUEST_HEROES` rows without a base hero, Diablo the guest
included). A hero is playable when its hero card, at least two of its Hero Powers and at least three of its Signature Treasures
are implemented; a power or treasure that is not is left out of the offers and listed in section 11. The engine's card waves
record which cards each wave made playable (`facts/README.md`, the fourteenth exception: cards wave 11, Duels).

## 10. Saved state

The Duels runs live in the retail adventures' save file (`retail-adventures.xml`, `RetailAdventureStore`) as an appended
element, `Duels`, with one record per mode; every field is append-only and carries a `ShouldSerialize` guard, so a save
written before Duels keeps its bytes and an older plugin reads a newer file with the element ignored. The file's version stays
1 (HANDOFF 5: no version bump outside a close-out; the element is new, not a changed field).

## 11. Content in this wave and what is left out

Cards wave 11 (facts/README.md, fourteenth exception; `AddedCards.Wave11Duels`, `CardSets/DungeonRun/DungeonRunDuels.cs`,
proof `tests/engine-proof/DuelsCardsProof.cs`, `--duels-cards-only`) adds 142 rows: 111 cards and 31 tokens and enchantments.
None is collectible.

**Played (111).** Nine heroes, each with at least two powers and three signature treasures (rule 9):

| Hero | Powers | Signature treasures |
| --- | --- | --- |
| Mozaki | Wyrm Bolt, Secret Studies, Frost Shards | Wand of Dueling, Elemental Learning, Embercaster |
| Turalyon | Bring on Recruits, Modest Aspirations | Men at Arms, Drocomurchanicas, Su Leadfoot |
| Illucia | Shadow Mend, Call of Madness | Fractured Spirits, Shadow Word: Void, Herald of the Scaled Ones |
| Rattlegore | No Guts, No Glory; Bruising | Collector's Ire, Brewster, Scrapmetal Demolitionist, Spiked Arms, Su Leadfoot |
| Reno | Amateur Mage\*, "Relicologist"\* | Reno's Lucky Hat\*, Reno's Crafty Lasso, Reno's Magical Torch |
| Brann | Spread Shot\*, Well Equipped | Ol' Faithful\*, Brann's Saddle\*, Titan-Forged Grapnel\*, Flo Slatebrand\*, Brann's Epic Egg\* |
| Elise | Elise's Might, Druidic Teaching\* | Starseeker's Tools\*, Elise's Machete\*, Addarah\* |
| Finley | New "Recruits"\*, Bubble Blower\* | Finley's Pith Helmet\*, Maxwell, Mighty Steed\*, Karl the Lost\* |
| Darius | Fire!\*, Fire Away!, Fire at Thee! | Safe Harbor\*, Grizzled Reinforcement\*, Tuskarr Raider\*, Seabreaker Goliath\*, Deck Swabbie, Draconic Munition |

\* a reprint row: the Duels card's text is the Tombs of Terror's (or the Monster Hunt's) card's word for word, and it plays as
that card (`reprintOf`). Elise's Might offers the Tombs power's own two choices. Darius starts with two Cannons, as the Monster
Hunt's Darius does.

15 passive treasures: pool 1 Small Pouches, Rocket Backpacks, Crystal Gem, Recycling, Fireshaper, Sandy Surprise, The Floor is
Lava; pool 2 Small Backpacks, Battle Stance, Ring of Refreshment, Bronze Signet, Hagatha's Embrace, Disks of Legend, Starving;
Ultra Rare Band of Bees. 34 active treasures, all reprint rows of an adventure treasure with the same text (Dungeon Run,
Monster Hunt, Heist, Tombs of Terror, Kazakusan's, Karazhan's Astral Portal).

SoloStone readings: "Improves during run" values (Herald of the Scaled Ones, Scrapmetal Demolitionist) start at 1 and gain one
at 4 and at 8 wins (`DungeonRunContent.DuelsImproveAtWins`); Scrapmetal Demolitionist shuffles Boomsday's Bomb (`BOT_511t`, the
same text) rather than the Duels Magnetic Mine row; Crystal Gem fills one extra Mana Crystal for the turn on its owner's first
two turns; Reno's Magical Torch starts at the row's own 4 damage.

**Left out (167 cards of season XIV, plus earlier seasons' passives).** Main reasons:

- Heroes (21 hero cards): Willow, Omu, Stelina, Slate, Lilian and Fireheart were not scripted in this wave (their powers and
  treasures lean on Soul Fragments, Corrupt, Outcast, Dormant, Evolve and similar per-class mechanics); Sai and Scarlet are
  Death Knights (Corpses and runes in a 15-card run deck); Vanndar and Drek'Thar (and their five variant cards each) are the
  Alterac loadout heroes; Diablo is a guest hero with a quest-style power.
- Powers and signature treasures of the nine heroes that need a mechanic this wave does not have (122 across all heroes,
  most belonging to the heroes left out): for the nine played heroes, Infinite Arcane, Yogg-tastic Tasties, Britz Blazebucket
  (Mozaki); From Golden Light, Royal Greatsword, Favored Racer, Humble Blessings (Turalyon); Mind Tether, Droplet of
  Insanity, Scion of the Deep, Joras Thuldoom (Illucia); Magnetic Mines, Auto-Armaments (Rattlegore); Arcane Craftiness,
  Sr. Tomb Diver, Lei Flamepaw, The Gatling Wand (Reno: their Duels numbers differ from the Tombs cards); Dino Tracking,
  Sr. Excavator (Brann); Starseeker, Sr. Navigator, Academic Research, Staff of Renewal (Elise); Power Up!, Truesilver Lance,
  Sr. Scout, Scales of Justice (Finley).
- Passive treasures: the client holds 105 Duels passive cards across all seasons; the 15 above are played, the rest are not
  scripted in this wave (Manastorm among them: it would change both players' mana before the mulligan).
- Active treasures (15): LOCUUUUSTS!!! (its Twinspell copy row is missing from the export), Mage Armor (its Karazhan original
  is not scripted), Overpowered and Blade of Quel'Delar / Quel'Delar (combine and passive originals), and Tiny Thimble, Sow the
  Seeds, Bag of Coins, Hunter's Insight, Loyal Sidekick, Detective Murloc Holmes, Amalgamate, Mindpocalypse, Jaws and Supercharge
  (no adventure original with the same text; not scripted in this wave).

# Wild format and every older expansion: design

Date: 2026-12-07. Owner decisions from the conversation of that day. Recon: every collectible card is implemented
(7,538 of 7,538, `Card.Implemented`); what is missing is access (ownership, packs, a playable Wild format).

## Intent

Every Hearthstone expansion's cards become usable: ownable, craftable, openable from that expansion's packs, and playable
in a real Wild format. It also unblocks the combined adventure's progression redesign (parked), which wants to pay gold
and packs that the player can open.

## Owner decisions

- D1 A set's packs become available only when every card in it works. Start with the older expansions; newest last.
- D2 Sets that never had a retail pack are craft only for now: Naxxramas (NAXX), Blackrock Mountain (BRM), League of
  Explorers (LOE), Karazhan (KARA), Demon Hunter Initiate, Path of Arthas, Galakrond's Awakening (YEAR_OF_THE_DRAGON).
- D3 Pack (booster) ids come from the client's code.
- D4 The hidden Core copies (CORE_HIDDEN) and the Classic-format copies (VANILLA) are ignored: in no format, no pack,
  not ownable.
- D5 A real Wild format (its own queue and random-card pool); Standard stays exactly as it is.

## Goals

- G1 A Wild format: the format picker offers Wild; Wild decks save and queue; a Wild match uses the Wild card pool for
  random generation; Wild legality = every opened set plus all of today's Standard (Hall of Fame / Legacy included).
- G2 Opened sets: one data file lists the opened sets in order. Opening a set makes its collectible cards ownable,
  craftable and Wild-legal, and (for a set with a retail pack) adds its pack to the shop, to pack stacks and to opening.
- G3 Packs follow today's fair-pack rules (5 cards, slot 1 Rare or better, Legendary and Epic pity, duplicate protection),
  per set, with per-set exclusions of cards that were never in that set's retail packs (sourced, else owner question).
- G4 Each set opens only after its own exposure test passes (below).
- G5 Waves, oldest first:
  - W1: Whispers of the Old Gods (OG), Mean Streets of Gadgetzan (GANGS), Journey to Un'Goro (UNGORO), Knights of the
    Frozen Throne (ICECROWN), Kobolds and Catacombs (LOOTAPALOOZA), The Witchwood (GILNEAS); craft only NAXX, BRM, KARA.
    Fix the known bugs UNG_061 and LOOT_051 first.
  - W2: Classic (EXPERT1, its existing pack), Goblins vs Gnomes, The Grand Tournament, The Boomsday Project, Rastakhan's
    Rumble, Rise of Shadows; craft only LOE. Fix EX1_158 and EX1_625 first.
  - W3 onward: Saviors of Uldum, Descent of Dragons (+ Galakrond's Awakening, craft only), then 2020-2024 in release order.
    Deck-rule cards (Tourist, Renathal, Zayle, Zilliax, E.T.C., Whizbang the Wonderful, Splendiferous Whizbang) open
    with their sets and need their deck rules in the deck builder.

## Non-goals

- Twist, Classic format, Arena with Wild cards, Battlegrounds, Duels.
- Wild opponent decks built for Wild (see "Wild opponents").
- The combined adventure's progression (parked until this lands).
- New card behaviour: cards are implemented; this project exposes them. Bugs found by exposure tests are fixed in the
  set's wave.

## Anti-goals (a failure even if it works)

- Standard changes: its pool, packs, decks, NPCs, goldens or match behaviour.
- Dungeon Run, Monster Hunt, Rumble Run, the Heist, Tombs or the combined mode change behaviour (their frozen legacy pools
  stay; wave cards stay out of them).
- A pack that can give a card that does not work, or a set opened with a failing exposure test.
- A missing client booster or store asset that breaks the whole shop (today one bad booster fails every tile).
- Client data committed to the repo (AGENTS.md hard rule).

## Constraints

- No Blizzard files or data extracted from a client in the repo: D3 is met by reading the ids from the player's own
  client while the plugin runs (the client's booster DBF, `GameDbf.Booster`, already read at `NativeShop.cs:1667`),
  never by committing them. The set-to-booster link is derived at runtime; if the client has no booster for a set, that
  set's pack is not sold (its cards stay craftable) and the log says why. The existing committed ids
  (`data/packs/eligibility-v1.json` `boosters`) are a separate question for the owner (flag); this project adds none.
- Gold and packs are SoloStone's offline economy only (no money of any kind).
- Goldens and baselines that pin pool or ledger hashes are re-recorded only with the owner's yes.

## Approaches considered

1. Real Wild format (picked, D5): Wild queue and pool beside an unchanged Standard. More work (format picker, queue, match
   pool, deck format) but faithful to retail.
2. Fold opened sets into Standard: little work, but Standard stops being retail's Standard and every Standard deck,
   opponent and balance shifts. Rejected.

## Design

- **Opened sets** (`data/formats/wild-v1.json`, new): ordered set list with, per set, `pack` (true/false per D2), the
  exclusions with sources, and the wave. Read by ownership, crafting, pack types, the Wild pool and the deck validator.
- **Formats**: Wild unlocked in `NativeFormatLock.cs`; `LocalDeck.Format` records Wild; deck validation per format;
  `NativeMatch` sets `PoolFormat` from the deck's format (today always Standard, `NativeMatch.cs:878-890`); the Wild
  random pool (`MatchRandomPools.WildExtra`, empty today) is the opened sets' cards.
- **Ownership**: the ledger universe (`LocalShop.cs:587-595, 1047-1064`) widens by the opened sets; the `AddedCards`
  exclusions are lifted per opened set for collection, crafting and the Wild pool only, not for the frozen adventure lists.
- **Packs**: pack types come from the opened sets with `pack: true`, not from the active Standard meta
  (`FairPackRules.cs:228-273`); the eligibility data gains those sets' card lists (STANDARD's pool unchanged); one shop
  product per pack type; a pack whose client booster or store prefab is missing is left out with a log line instead of
  failing the shop (`NativeShop.cs:1664-1668`).
- **Exposure test per set**: every collectible card of the set is played in real engine games (fair AI both sides,
  decks built through the deck builder path, Wild pool): 0 faults, 0 fallbacks, 0 swallowed leaf exceptions; saving while a
  Discover or choice is open and loading back works; the set's pack generation passes the fair-pack checks; then a live
  check on the owner's PC (open a pack, the collection, a Wild match).
- **Wild opponents** (my call, flagged): until Wild decks exist, the Wild queue uses today's NPC decks (Standard decks
  are Wild-legal).
- **Ranks** (my call, flagged): Wild has its own rank, as in retail.

## Settled after the builder check (my calls, flagged for the owner)

- C1 Wild legality at W1: Wild = today's Standard + Hall of Fame / Legacy + Classic (EXPERT1) + the opened sets, minus
  every card still behind a wave. LEGACY's and EXPERT1's wave cards open in W2 with their exposure test.
- C2 Card identity: ownership, crafting, disenchanting and pack duplicate protection stay per card id (as today). The deck
  copy limit across same-name copies (CORE / LEGACY / EXPERT1 ids) follows retail's deck rule, researched with a source in
  W0; unsourced = owner question before any set opens.
- C3 Opening a set: `wild-v1.json` lists every planned set with `opened` false; a set's `opened` turns true in the commit
  that also lands its passing exposure test. The owner's live check follows per test package, as for the adventures; a
  failed live check closes the set again. The next wave does not wait for it.
- C4 W0 (infrastructure, before W1): the Wild format, opened-set data, ownership, packs decoupled from the active meta,
  runtime booster resolution with one log line per planned pack (found / no booster / no store art), the shop skipping a
  pack it cannot show, and the deck-rule research of C2. Its first live test answers O2.
- C5 Dust: no economy change; craft-only cards are paid with the existing dust (disenchanting, duplicates).
- C6 Pack card lists for the new sets are derived at runtime from facts and `wild-v1.json` (with its exclusions); the
  pinned STANDARD manifest, its hash and the fair-packs goldens stay unchanged.
- C7 Wild queue: ranked, casual and practice, as Standard has; its own rank and season state; quests and rewards count
  Wild matches as they count Standard ones.
- C8 Standard generation never sees opened sets: the random pools and the engine's class generation lists become
  format-aware where needed so a Standard match is byte-identical to today.

## Left to the builder

File layout, the runtime set-to-booster resolution, the exposure harness (extend the existing suites), per-set
exclusion research (wiki sources; unsourced = owner question), shop tile order (release order), and wave sizing.

## Open (owner)

- O1 The booster ids already committed for the current Standard sets came from the client enum: keep, or move them to
  runtime resolution too.
- O2 Whether client 37.0 still has each old booster's record and art: only visible on the owner's PC (a log line per pack
  in W0 tells us). Owner (2026-12-07): a set whose booster or store art the client lacks is craft only for now.

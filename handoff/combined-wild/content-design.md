# Combined Wild run: new content (spec D9), as built

Each item: the playstyle or gap it serves, what it does, where it appears, and what proves it. Every item is for the Wild
ruleset only: a Legacy run never meets it, and a Legacy run walked with and without the content file saves the same XML
(`c-wild-content` section L). Every item has a script or data row, an admission row where it is a card, display text, and
a regression in `verify/suites/wild/c-wild-content` that plays it through the run setup path (`DungeonRun.BuildPlan` ->
`DungeonRunSetup.Configure` / `ApplyAfterStart`) with the fair AI on both sides: 0 faults, 0 fallbacks, 0 swallowed leaf
exceptions. Names are SoloStone's own; the text is plain and short.

## Where it lives

| Part | File |
| --- | --- |
| Data: ghosts, ghost decks, treasures, tavern rows, twist rows and pools | `data/dungeon-run/content-wild-v1.json` |
| Loading it onto the run data (Wild-only flags), deck mechanics, tavern pools | `plugin/DungeonRun/DungeonRunWildContent.cs` |
| Engine scripts: treasures, twists, tavern shells | `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunWild.cs` |
| Admission rows (card shells only, flagged Wild only) | `plugin/DungeonRun/DungeonRunAdmission.WildContent.cs` |
| Tavern ops `wildPack`, `metaShipment`, `eraSwap` | `plugin/DungeonRun/DungeonRunTavern.cs` |
| Regression | `verify/suites/wild/c-wild-content` (baseline `verify/baseline/runs/c-wild-content.txt`) |

The runtime embeds the file (`SoloStone.DungeonRun.content-wild-v1.json`) and applies it after the run data is parsed.
Each row it adds carries `WildOnly`. Non-Wild runs skip such a row when bosses are sequenced, treasures and tavern options
are offered, and twists are rolled. The engine registry gains two content kinds: `Rule` (a twist's display shell, with an
effect and/or start hooks) and `TavernOption` (display only). Every shell is a borrowed, unscripted Tavern Brawl entity.
No client asset is added. Ghost hero portraits and powers are existing cards.

## Bosses: "Ghosts of the Meta" (11)

Gap: the old boss roster plays adventure decks, but the Wild roster's identity is its famous ladder decks. One boss per
class plays a full 30-card historical meta deck from `meta-recipes-v1.json`. Where the book had a spare, the archetype is
one the player decks did not use. Every card is in the universe, scripted, and admitted for the boss. The hero is the
class's alternate basic hero and the power is the class's upgraded basic power (the Justicar-era forms already in the
engine). The name is "Ghost of <Archetype> (<era>, <year>)".

| Ghost | Hero | Power | Era |
| --- | --- | --- | --- |
| `ghost_druid_jade` Jade Druid | HERO_06b | AT_132_DRUID | Gadgetzan, 2016 |
| `ghost_hunter_face` Face Hunter | HERO_05b | AT_132_HUNTER | Goblins vs Gnomes, 2015 |
| `ghost_mage_freeze` Freeze Mage | HERO_08a | AT_132_MAGE | Classic, 2014 |
| `ghost_paladin_secret` Secret Paladin | HERO_04d | AT_132_PALADIN | Kobolds and Catacombs, 2018 |
| `ghost_priest_big` Big Priest | HERO_09b | AT_132_PRIEST | Kobolds and Catacombs, 2018 |
| `ghost_rogue_miracle` Miracle Rogue | HERO_03b | AT_132_ROGUE | Wild, 2016 |
| `ghost_shaman_control` Control Shaman | HERO_02b | AT_132_SHAMAN | Wild, 2017 |
| `ghost_warlock_zoo` Zoo Warlock | HERO_07b | AT_132_WARLOCK | Wild, 2018 |
| `ghost_warrior_pirate` Pirate Warrior | HERO_01a | AT_132_WARRIOR | Gadgetzan, 2016 |
| `ghost_deathknight_frost` Frost DK | TOY_829 | HERO_11bp2 | March of the Lich King, 2022 |
| `ghost_demonhunter_aggro` Aggro Demon Hunter | AV_204 | HERO_10bp2 | Ashes of Outland, 2020 |

Changes from the plan:
- Shaman plays Control Shaman. The Evolve Shaman recipe has 29 cards and the Totem Shaman recipe has unscripted cards.
- Death Knight plays Frost. The Blood recipe is a 40-card deck.
- Death Knight and Demon Hunter have no alternate basic hero card, so their ghosts show a collectible hero card as the
  portrait (Q31).

Where they appear: band 2 (`pools: ["band2"]`), which is the act II and III boss pools of the Wild schedules. The
Legacy schedule, the encounter draws and `encounters-v1.json` are unchanged. A ghost's health follows the act band, like
any other boss. A ghost has no fixed deck size row: its plan plays the whole 30-card deck.

Proof:
- D1-D9: data, validation, one ghost per class, 30 cards, upgraded power, portrait.
- A1: every ghost card is admitted for the boss.
- O1: ghosts are drawn only in act II-III fights.
- G0-G3: every ghost plays 2 real games against Wild player decks, 22 games in all.

## Tavern options (3)

All three are Wild only, cost 1 gold, weight 2 in every act, and can be bought at most once per run. Each purchase is
recorded in `DungeonRunState.WildTavernBuys`, an append-only save field written only when it is not empty.

- **Wild Pack Stall** (`wild_pack_stall`, shell TB_Presents_001, op `wildPack`): Bob opens a 5-card pack of universe
  cards of the run's classes or Neutral. Each slot rolls the real pack odds (common 71.5%, rare 22.9%, epic 4.4%,
  legendary 1.2%). The fifth slot is Rare or better when the first four were all Common, and no card repeats. You keep
  one, and it joins the deck. Gap: the bigger roster is otherwise reached only through buckets; this lets a player gamble
  on any era.
- **Meta Shipment** (`meta_shipment`, shell TB_SC20_001a, op `metaShipment`): adds 2 random cards from the run classes'
  usable meta recipes, any archetype. Gap: pushes runs toward recognisable meta shells.
- **Era Swap** (`era_swap`, shell TB_012, op `eraSwap`): Bob shows 3 deck cards (never a treasure card) that have a
  target, and you pick one. It turns into a random universe card of the same class and printed Cost from a different
  set. Gap: leans into "every card legal" chaos, and fixes dead starters. Change from the plan: you pick from 3 sampled
  deck cards, the tavern's pick flow, not from the whole deck (Q34). TB_OG_027, the first shell planned, has an engine
  card definition, so the shell is TB_012.

Every pool honours the run deck's own add rules (`DungeonRunDeck.AddError`).

Proof:
- V1-V6: pack shape and rarity, keep one, shipment +2 and gold -1, swap with the same class and Cost from another set,
  once per run, never for Legacy.
- O4: every option is offered in Wild walks and bought at most once.

## Treasures (8)

Wild treasures appear at the Wild treasure floors like any other treasure (`TreasureOfferedOn` plus
`DungeonRunWildContent.Offerable`). They are weighted up by deck mechanic: for a Wild run, `TreasureAffinityTags` adds
the deck's mechanics, so an affine treasure is weighted x1.5 like any tag match. The deck mechanics are highlander, jade,
cthun, quest, outcast and corpse (corpse also covers any Death Knight card).

| Treasure | Shell / effect | Tags | Exact effect |
| --- | --- | --- | --- |
| Highlander Charter `highlander_charter` | start hook | highlander | If the deck and opening hand hold no two cards with the same id at the start, draw the deck's highest-cost minion (the first in deck order on a tie) and gain 5 Armor. |
| Questing Satchel `questing_satchel` | start hook | quest | Start with a random Quest of your class in hand: a scripted Quest (not a Questline or Sidequest) from the match's generation pool. |
| Jade Shrine `jade_shrine` | start hook | jade | The Jade Golem counter starts at 3, so the first Jade Golem is a 4/4. |
| C'Thun's Altar `cthun_altar` | start hook | cthun | Shuffles C'Thun (OG_280) into the deck, then runs the engine's C'Thun ritual at +4/+4. The set-aside proxy becomes 10/10, and the C'Thun copies it when drawn. |
| Gemini Amulet `gemini_amulet` | TB_PickYourFate_1_Ench | heropower | Your Hero Power is upgraded (the run's upgrade map, like Justicar's Ring) and costs (1) less (a hero-power aura). Like LOOTA_802, it is offered only to a run whose power has an upgraded form. |
| Grave Shovel `grave_shovel` | start hook | corpse | Start with 6 Corpses (`CorpseRules`). Offered only to a run whose deck has Corpse cards or any Death Knight card. |
| Illidari Blindfold `illidari_blindfold` | TB_PickYourFate_3_Ench | outcast | Your Outcast cards in hand cost (1) less. |
| Every-Card Grimoire `every_card_grimoire` | TB_014, active, 2 Mana | spells | Discover a card from any set, then shuffle this card back into your deck. |

Change from the plan: the Grimoire's "once per turn" became "shuffles itself back". It returns at most once per draw,
because a deck card has no "once per turn" (Q33). It is named Every-Card Grimoire.

Proof:
- X1-X9 check each exact effect against a control match of the same seed, with the state before and after.
- O3, O5 and O6 cover offers, affinity and Grave Shovel gating.
- P1-P3: each treasure plays one real game with a deck that shows it.

## Twists (2)

Both are Wild-only global rules, flagged `twist` with provenance `WILD`. They are rolled from the Wild twist pools of the
`acts-v4h` and `acts-v4t` schedules (`act.WildTwistPool`, every act), which a Legacy run never reads.

- **Format Chaos** (`format_chaos`, shell TB_PickYourFate_5, effect TB_PickYourFate_5_Ench on both players): at the start
  of each player's turn, that player adds a random Legendary of their class or Neutral from the generation pool to their
  hand. It is incompatible with rules flagged `handAdd`.
- **Pack Rain** (`pack_rain`, shell TB_PickYourFate_6, start hook): each player starts with 3 extra cards of their class
  or Neutral, with each card's rarity rolled at the real pack odds. It is flagged `handAdd`, which excludes Format Chaos,
  and it is incompatible with ULDA_715 and DALA_859, which also crowd the opening hand, and with the schedule modifier
  `mod_open_road`. Each exclusion carries its reason in the data.

Proof:
- T1-T4: the exact effects, the pack odds and the exclusions.
- O2: both twists are rolled in Wild walks.
- P1-P3: each twist plays one real game.

## Admission

Card shells only: treasure keys and ghost ids are not cards. The family `wild-global-rule` admits TB_PickYourFate_5 and
_6 for the Rule scope. The family `wild-run-content` admits the player shells: TB_PickYourFate_1_Ench, _3_Ench and
_5_Ench, TB_014, TB_Presents_001, TB_SC20_001a and TB_012. The rows are additive, appended through `RulesWild()`. Like
every listed id, each shell joins the generated-card exclusion lists. They are non-collectible, so no generation pool
held them and no generated card changes. The catalogs do not read these lists. `c-admission` names the two families
beside the other non-ledger rows, and `c-content` accepts a spell shell for the two new content kinds.

## Hero powers

None added. Every class row keeps its 3 powers, and the new decks fit them (Q35).

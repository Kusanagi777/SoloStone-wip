# Per-meta card files

> **Card data: not ours.** Card names, card text and card numbers in this folder belong to Blizzard Entertainment.
> They were taken from the Hearthstone game client (version 37.0.0). SoloStone claims no rights in them, and none of
> this repository's licences (AGPL, CC BY) cover them. They are here only so the rules engine can show and play the
> cards. See [NOTICE](../NOTICE) section 5. The locale files described below are the same: Blizzard's card text.

One JSON file per meta. The engine embeds the file and loads every card from it, in file order. A file is frozen once shipped, so a meta reads and plays the same on any client. One exception, approved by the owner on 2026-11-15 (#117): the shipped `violet-hold-2026-09` file gained the spell-school tag (1635) on 579 base spell rows that predate spell schools, so a card shows and counts its school in a match.

A second owner-approved exception (2026-11-20): rows move to the 37.0 definition, so the meta matches retail of September 2026. Base rows are the 38377 definitions except the ids listed in `clientRows` of the drift file (below), which are rebuilt from the 37.0 client export.

A third owner-approved exception (2026-11-27, cards wave 1): the file gained 665 overlay rows for collectible 37.0 cards it did not have, 634 reprints of cards the engine already plays (hidden Core copies, Classic-format `VAN_` copies, Caverns of Time and other set reprints) and 31 cards with keyword text only. No existing row changed. One overlay row that was not playable (CORE_CS2_231) joined the same wave. The ids of a wave are listed in `waves` of the generator's overrides file and in the engine's `CardSets/Client/AddedCards.cs`; the engine keeps every frozen pool, Dungeon Run list and snapshot key as it was before the wave (see [tools/README.md](../tools/README.md), "Adding cards to a shipped meta").

A fourth owner-approved exception (2026-11-27, cards wave 2, added in batches): the file gains overlay rows for collectible 37.0 cards the engine plays with a script of its own, written from its existing templates, and the rows those cards need for their tokens, Choose One options and enchantments. No existing row changes. The first batch added 51 Classic-format `VAN_` copies and 8 such rows; the second 51 more copies and 7 such rows, and made playable one Classic-format row the file already had (`VAN_EX1_572`, which keeps its row: `AddedCards.PriorRows`); the third 46 Ashes of Outland, Demon Hunter Initiate and Legacy cards and 21 such rows, eight of the cards hidden Core copies of the others (reprint rows through `reprintOf`, whose original is a card of the same wave); the fourth 55 Scholomance Academy and Darkmoon Faire cards and 24 such rows, five of the cards hidden Core copies of the others; the fifth 50 Forged in the Barrens and United in Stormwind cards and 16 such rows, five of the cards hidden Core copies of the others; the sixth 42 Fractured in Alterac Valley, Voyage to the Sunken City and Galakrond's Awakening cards and 10 such rows, one of the cards a hidden Core copy of another; the seventh 43 March of the Lich King, Path of Arthas and hidden Core and Legacy cards and 13 such rows, nine of the cards reprint rows (six copies of the batch's own cards, and three hidden Core copies of cards the engine already played, which print their originals' numbers); the eighth 56 Murder at Castle Nathria, Festival of Legends and TITANS cards and 22 such rows, fourteen of the cards hidden Core copies of the others; the ninth 66 Showdown in the Badlands, Whizbang's Workshop, Perils in Paradise, The Great Dark Beyond and Caverns of Time cards and 17 such rows, one of the cards a hidden Core copy of another. The wave's cards are `waves` entry 2 of the generator's overrides file and `AddedCards.Wave2` in the engine (their extra rows `AddedCards.Wave2Support`); as for wave 1, the engine keeps every frozen pool, Dungeon Run list and snapshot key as it was.

A fifth owner-approved exception (2026-11-30, cards wave 3, added in chunks): the file gains overlay rows for the remaining trivial and easy collectible 37.0 cards and the rows they need for their Choose One options, and the wave makes playable cards whose rows the file already had (unscripted stubs until then, which keep their rows: `AddedCards.Wave3PriorRows`). No existing row changes. The first chunk added 15 cards (hidden Core copies, three Classic-format `VAN_` copies and a Caverns of Time copy; nine of them reprint rows through `reprintOf`, among them copies of the chunk's own Descent of Dragons cards, and `CORE_LOOT_204`, which plays as a card of its own) and 4 such rows, and made playable 52 Descent of Dragons, Saviors of Uldum, Rastakhan's Rumble, League of Explorers and Goblins vs Gnomes cards the file already had. Those 52 are in the frozen legacy lists that random generation and the Dungeon Run read: behind the engine's wave gate (`WaveGate`) every filter of those lists still reads them as the unscripted stubs they were, so no draw moves. The second chunk added 89 cards (hidden Core copies, Classic-format `VAN_` copies, Caverns of Time copies and Wild copies of Core cards, 29 of them reprint rows through `reprintOf` and the others with a script of their own where the engine's original plays an older text) and 10 such rows (a token and enchantments), and made playable four rows the file already had (`DRG_403`, `EX1_154` and `EX1_160`, which are in the frozen lists too and behind the gate, and the overlay row `CORE_VAN_EX1_572`); six cards of the chunk's list were left out (needing a school-specific Spell Damage, a floor on a cost aura, a Dormant revive condition, enchantments with numbers no row has, or Lifesteal for all spells). The third chunk added the 83 Classic-format `VAN_` copies wave 1 had left out because retail's copy has no spell school (or no race) where the engine's original has one: each keeps its own row's tags, so none inherits the original's school or race (a reprint takes the original's behaviour, never its tags), 82 as reprint rows through `reprintOf` and Bane of Doom (`VAN_EX1_320`, whose retail text deals 3 damage) with a script of its own. The fourth chunk added 14 cards that needed a rule the engine did not have (Alterac Valley objectives with an aura, Imprisoned minions, a Discover from the deck, a Harmonic spell, a conditional Outcast target, Spell Damage for the next spell, and the six cards the second chunk had left out: school-specific Spell Damage, a cost reduction that stops at (1), Malorne's Dormant revive, two Caverns of Time cards whose enchantment numbers the engine's originals do not print, and Lifesteal for all spells; `WON_350` is a reprint row through `reprintOf`) and 7 such rows (the other Harmonic form, enchantments and Dormant conditions). Where 254477 stores Spell Damage or Overload as a flag (`SPELLPOWER`/`OVERLOAD` 1 or absent for a text of +2, +5 or Overload (1), and `SPELLPOWER_NATURE` 1 for Nature Spell Damage +3) the row carries the text's value as a patch. The wave's cards are `waves` entry 3 of the generator's overrides file and `AddedCards.Wave3` in the engine (their extra rows `AddedCards.Wave3Support`); as for waves 1 and 2, the engine keeps every frozen pool, Dungeon Run list and snapshot key as it was.

A sixth owner-approved exception (2026-11-30, cards wave 4, added in batches): the file gains overlay rows for collectible 37.0 cards of medium difficulty (existing mechanics under new effect wording) that the engine plays with a script of its own, written from its existing templates and tasks, and the rows those cards need for their tokens, Choose One options and enchantments, and the wave makes playable cards whose rows the file already had (unscripted stubs until then, which keep their rows: `AddedCards.Wave4PriorRows`; the ones the frozen legacy lists hold are behind the engine's wave gate, as for wave 3). No existing row changes. Seventeen batches (M1 to M17) took 2,298 medium cards and made 1,874 of them playable, plus Arcane Bolt (`RLK_843`), which M7 added for a card that generates it: 1,875 wave cards. 1,783 of them are new overlay rows, 194 of those reprint rows through `reprintOf` (hidden Core copies, Caverns of Time and other copies that play as their originals); the other 92 the file already had (54 Descent of Dragons, 28 Saviors of Uldum, 3 Goblins vs Gnomes, 2 League of Explorers, 2 Legacy, 1 The Grand Tournament, 1 Rise of Shadows, 1 hidden Core copy), 90 of them in the frozen legacy lists and behind the wave gate. The wave adds 1,066 such rows (Twinspell copies, whose base row names its copy through `patches.overlay` because 254477 carries no copy tag; tokens, enchantments, Choose One options, Harmonic and Dissonant forms, Drink stages, Crewmates, Dormant conditions and others). By batch: M1 115 Galakrond's Awakening, Descent of Dragons, Saviors of Uldum and older cards; M2 185 Ashes of Outland, Demon Hunter Initiate and Scholomance Academy; M3 141 Darkmoon Faire and Legacy; M4 118 Forged in the Barrens; M5 123 United in Stormwind; M6 106 Fractured in Alterac Valley; M7 121 March of the Lich King and Path of Arthas; M8 101 Murder at Castle Nathria; M9 111 Voyage to the Sunken City; M10 and M11 196 hidden Core copies; M12 108 Festival of Legends; M13 78 Showdown in the Badlands; M14 78 TITANS; M15 96 Whizbang's Workshop; M16 93 Perils in Paradise; M17 104 The Great Dark Beyond and Caverns of Time. The 424 cards that need a mechanic the engine lacks stay out of the wave (the Galakrond family and Invoke, Quests that reward a Hero Power, Titans' abilities, Plagues, Concoctions, the Abyssal Curse, hand position and adjacency, game-long counters and others; the batch reports list them). The wave's cards are `waves` entry 4 of the generator's overrides file and `AddedCards.Wave4` in the engine (their extra rows `AddedCards.Wave4Support`); as for the earlier waves, the engine keeps every frozen pool, Dungeon Run list and snapshot key as it was.

The file and its locale files are generated by `tools/gen_card_facts.py` (see [How the files are generated](#how-the-files-are-generated); `--check` fails on a stale file). Base rows come from the client's card definitions (build 38377), which predate spell schools; the spell school (tag 1635) of a base row without one, the `clientRows` and the overlay come from client build 37.0.0.254477. The overlay was first made from the private client card export (its SHA-256 is the overlay's `exportSha256`) by `tools/gen_card_overlay.py`, which is not in this repository. Apart from that tag, the `clientRows` and the overlay, nothing is taken from build 254477.

## Schema, version 1

```text
{ "schemaVersion": 1, "meta": "<label>",
  "cards":   [ <row>, ... ],
  "overlay": { "schemaVersion": 1, "sourceBuild": "<client build>", "exportSha256": "<hex>", "cards": [ <row>, ... ] } }
```

| Row field | Required | Meaning |
|---|---|---|
| `id` | yes | Card ID |
| `dbf` | yes | Numeric card ID. Not unique: two pairs of base cards share one |
| `name` | overlay rows | English name. Absent means no name |
| `text` | overlay rows | Raw English text. Absent means no text, which is not the same as `""` |
| `textHash` | with `text` | First 16 hex digits of the SHA-256 of `text` as UTF-8, for the client drift check. The loader does not read it |
| `tags` | yes | `[tag, value]` integer pairs in source order, except that the spell school (tag 1635), where the generator adds it, is inserted in tag-number order (the source tags are already sorted, so no other tag moves). A list, so a duplicate tag still fails at load as it did from XML |
| `refs` | no | Referenced tags, same shape. The first value per tag wins |
| `reqs` | no | `[requirement, parameter]` pairs in order |
| `entourage` | no | Generated-card IDs in order |
| `originalId`, `originalDbf` | no | Overlay only: the card this one reprints (a base row, or for a card added by a wave also an overlay row) |
| `snapshot` | no | Overlay only: a private token definition, never added to the card list |

`cards` and `overlay.cards` keep their source order: it sets the order of the card list, and so of random pools and the first card per `dbf`. Overlay rows get the overlay rules in `CardLoader.Build`.

## Drift file

`facts/drift/<meta>.json` (a subfolder, so nothing that lists `facts/<meta>*.json`, such as the locale loaders, the plugin's embedded locale files and the launcher staging, ever sees it). It holds ids, classes and field keys only: no card text and no export values.

```text
{ "schemaVersion": 1, "meta": "<label>", "clientBuild": "<client build>", "exportSha256": "<= overlay.exportSha256>",
  "clientRows": [ "<id>", ... ],
  "allowlist":  [ { "id": "<id>", "class": "<class>", "fields": [ "tag:48", ... ], "reason": "<short>" }, ... ] }
```

- `clientRows`: base rows the generator rebuilds in place from the client export (id, dbf, name, text, tags minus zero values with a weapon's tag 45 as 187, referenced tags). The row keeps its own tag 183 and its `reqs`/`entourage`. The id must be a base row, not a non-snapshot overlay id, and its dbf and type tag (202) must equal the export's. These rows keep the base rows' translation sources when their English text stays the same. Sorted, unique.
- `allowlist`: base rows in scope that still differ from the export and are held. `fields` is the exact set of differing fields (`dbf`, `name`, `text`, `tag:N`, `ref:N`, or `absent` when the export has no card with that id), sorted. Sorted by id. Classes: `rework` (type or identity change), `script` (text or effect changed; the engine script changes with the row), `balance-held` (a stat change the data could carry, held), `tags-held` (an engine-read tag change, held), `text-layout` (text differs only in layout; held until the hsdata 254477 locale source is available), `export-quirk` (the export encodes it differently from what the engine plays), `absent` (no 37.0 card with this id).

The comparison (`private/tools/card_drift.py`): for each base row without a non-snapshot overlay row, against the export card of the same id: `dbf`; `name` and `text` exact (absent equals empty); integer `tags` as a map with value 0 equal to absent, tag 183 (card set) ignored, and a weapon's tag 45 counting as 187 when the export has no 187; referenced tags likewise. Not compared: the export's tag lists, referenced tag lists and string tags; base `reqs` and `entourage`. Out of scope (not compared): export sets TB, BATTLEGROUNDS, CREDITS, MISSIONS and set 1143, and ids with the prefixes TB, FB, BGS, BG, TBA, TBST, EVILBRM, BRMA, BRMC, NAX, NAXM, LOEA, KARA, ICCA, LOOTA, GILA, TRLA, BOTA, DALA, ULDA, CRED, TU, WE, TOT, HRW, unless the export marks the card collectible.

The guard (`card_drift.py --check`, part of the private gate): an in-scope row that differs and is not allowlisted fails; so does an allowlisted row whose differing fields are not exactly its `fields`, or that now matches or is out of scope, a `clientRows` id that still differs, and any growth of the allowlist (a new id, or a new field on an id) against newest merge-base(s) with `main` and `origin/main`. The allowlist may only shrink. CI has no client export, so it runs only the structural suite `facts-drift` (`python3 tests/run.py --suite facts-drift`).

## What is left out

The engine never reads these, so the generator drops them:

- other locales (their card text is in the locale files below; their names are not shipped)
- string tags other than name and text: artist, flavor, how-to-earn, targeting arrow text
- `version`, `name` and `cardID` attributes
- `build` and `setOverridesSha256` on the XML roots

The current file has no `reqs` or `entourage` rows because neither XML has any. Those come from the card scripts.

## Locale files

`violet-hold-2026-09.<locale>.json`, one per non-English client locale: `deDE esES esMX frFR itIT jaJP koKR plPL ptBR ruRU thTH zhCN zhTW`. They hold card text only, so SoloStone can show its frozen text in the client's language. English stays in the main file. The plugin embeds all thirteen, uncompressed (about 12 MB), and reads only the running client's locale, the first time a card's text is needed. A card a locale file does not translate shows the English text.

```text
{ "schemaVersion": 2, "meta": "<label>", "locale": "<locale>", "baseSourceBuild": "38377",
  "overlaySourceBuild": "<client build>", "overlayLocaleSource": "hsdata <tag>", "overlayLocaleSha256": "<hex>",
  "excluded": [ "<id>", ... ], "missing": [ "<id>", ... ], "tokenMismatch": [ "<id>", ... ], "retailText": [ "<id>", ... ],
  "text": { "<id>": [ "<key>", "<raw text>" ], ... } }
```

- `text` maps card ID to the raw text in the client's own format: the same `$`, `#`, `[x]`, `{0}` and `|4(...)` markers as the English text, with every `@` variant kept. Nothing is filled in, so the client builds the final string as it does for English.
- `key` is the FNV-1a 32 hash (8 lowercase hex digits) of the UTF-8 of the English text the translation was made from, trimmed of whitespace at both ends. The plugin hashes the engine's current card text the same way (without its ` @spelldmg` suffix) and uses the translation only when the two agree. The engine rewrites 23 cards after load to the client's current text (Twig of the World Tree, Druid's Choose One cards, the Overload and Charge-to-Rush changes, Blowtorch Saboteur since cards wave 3, and so on), so a translation of the card file's text would say something else. For those ids (`retailText`) the translation is hsdata's, and `key` is the hash of the engine's English, which is hsdata's English with layout marks undone; the launcher tests check that against the engine, and fail if a translation's key matches neither the card file's English nor, for a `retailText` id, the engine's. A rewrite that matches no hsdata text would not be listed and would show English. A later engine edit falls back the same way, and a card file regenerated without its locale files fails the generator's `--check` and the launcher tests.
- Every row of the card file that has English text has an entry, except the IDs in `excluded` (the source's English differs from the card file's: today none), `missing` (the source has no text in this locale: 25 or 26 since cards wave 4, all enchantments, tokens or modes outside the Standard collection) and `tokenMismatch` (the translation has other `$N` or `#N` numbers than the English: 0 to 9 per locale since cards wave 4, e.g. BE_854 and JAIL_515 in ruRU, and DMF_702 in jaJP since wave 2's fourth batch). Those show English (a `retailText` id counts its hsdata English for the `$N` and `#N` check). `retailText` is the same list in every file: the ids the generator's `ENGINE_RETAIL_TEXT` names. Overlay snapshot rows (private token definitions) are not listed: the base card's text is what plays.
- Sources: base cards, the localized text of the same card definitions as the card file (build 38377); overlay cards, HearthSim's `hsdata` card definitions for the 37.0.0.254477 client build (`overlayLocaleSha256` is the SHA-256 of that `CardDefs.xml`). A base card whose text exists only in English there takes its other languages from the same `hsdata` file. A translation is kept only when the source's English text equals the card file's, apart from whitespace at either end.

The generator takes the `hsdata` file as an input path and refuses any other file. Like the English text, the translations are frozen: a newer client may word a card differently.

## How the files are generated

`tools/gen_card_facts.py` (Python 3, standard library) rebuilds `<meta>.json` and its 13 locale files byte for byte, offline, from
two public inputs pinned by SHA-256 and two committed files:

- HearthSim's `hsdata` `CardDefs.xml` at tag 38377 (the base rows) and at tag 254477 (everything from client build 37.0.0.254477,
  and the translations the base build lacks);
- `facts/generator/<meta>.json`: what no public export holds. The id lists (appended base rows, overlay rows, snapshots,
  reprints, the engine's retail-text ids) and `patches`, the frozen difference per row between the generator's rules and the
  shipped row: on the 30 appended rows hand data, elsewhere where the private client export encodes a card differently from
  `hsdata` (zero-valued tags, trailing spaces, a few tags and referenced tags). Ids, tags and whitespace only, no card text;
- the drift file's `clientRows`.

With the private client export, `--check --client-export` also proves the overlay and client rows against it. Commands, the
test suite (`facts-generator`) and the steps for a new build: [tools/README.md](../tools/README.md).

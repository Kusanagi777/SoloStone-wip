# Wild W1: pack exclusions and their sources

Task W1.2 of `docs/superpowers/plans/2026-12-07-wild-format-and-old-expansions.md`. All pages were read on 2026-12-07.
The exclusions themselves are the `exclusions` rows of the W1 sets in `data/formats/wild-v1.json`.

## Rule

A card is excluded from its set's pack pool only when a source says its Regular copy was never opened from that set's
retail packs. Examples are a first-pack bonus, a login reward or another special unlock. A card that was granted at
launch but was also in packs stays in the pool. An example is the random Death Knight hero card from the Knights of the
Frozen Throne prologue.

Each set page's "How to get" section lists the set's uncraftable cards under "These specific cards can be obtained
through other means". The card pages give "How to get" per copy.

## Per set

| Set | Excluded | Source |
|---|---|---|
| OG (Whispers of the Old Gods) | OG_280 C'Thun, OG_281 Beckoner of Evil | Set page: opening the first pack awards one C'Thun and two Beckoner of Evil, "These cards are not otherwise available except through crafting". Card pages: the Regular copy "cannot be crafted or opened from card packs". https://hearthstone.wiki.gg/wiki/Whispers_of_the_Old_Gods, https://hearthstone.wiki.gg/wiki/C%27Thun, https://hearthstone.wiki.gg/wiki/Beckoner_of_Evil |
| GANGS (Mean Streets of Gadgetzan) | none | Set page: packs, crafting, a launch quest chain of 6 packs and a pre-order of packs. No uncraftable card and no card given away. https://hearthstone.wiki.gg/wiki/Mean_Streets_of_Gadgetzan |
| UNGORO (Journey to Un'Goro) | none | Set page: packs, crafting, Tavern Brawl packs and login rewards of packs plus a golden Volcanosaur (a pack card). No uncraftable card. https://hearthstone.wiki.gg/wiki/Journey_to_Un%27Goro |
| ICECROWN (Knights of the Frozen Throne) | none | Set page: the prologue awards "a random Legendary hero card", and those hero cards are also pack cards. ICC_314 The Lich King and ICC_854 Arfus: "The Regular version can be opened from" Knights of the Frozen Throne packs. https://hearthstone.wiki.gg/wiki/Knights_of_the_Frozen_Throne, https://hearthstone.wiki.gg/wiki/The_Lich_King, https://hearthstone.wiki.gg/wiki/Arfus |
| LOOTAPALOOZA (Kobolds & Catacombs) | LOOT_357 Marin the Fox | Set page: Marin the Fox is the only card under "obtained through other means". Card page: "uncraftable", "cannot be crafted or opened from card packs"; a login reward from 2017-11-06 to 2017-12-07, later granted on owning a Kobolds & Catacombs pack. The legendary weapons are pack cards (checked: LOOT_108 Aluneth). https://hearthstone.wiki.gg/wiki/Kobolds_and_Catacombs, https://hearthstone.wiki.gg/wiki/Marin_the_Fox, https://hearthstone.wiki.gg/wiki/Aluneth |
| GILNEAS (The Witchwood) | none | Set page: packs, crafting and a pre-order of packs. No uncraftable card and no card given away. https://hearthstone.wiki.gg/wiki/The_Witchwood |

The craft-only W1 sets NAXX, BRM and KARA keep `pack: false` and have no pack pool, so they have no exclusions.

## Pack pools after the exclusions

These counts follow the `PackCards` rule. A pool holds the set's collectible cards without the FREE rarity, its exclusions
and `neverWild`, plus its include rows (GILNEAS: the six Hall of Fame cards below). Every pool meets the `FairPackRules.Pool` minimums: Common, Rare and Epic at least 3 each, and Legendary
at least 5.

| Set | Common | Rare | Epic | Legendary | Total |
|---|---|---|---|---|---|
| OG | 49 | 36 | 27 | 20 | 132 |
| GANGS | 49 | 36 | 27 | 20 | 132 |
| UNGORO | 49 | 36 | 27 | 23 | 135 |
| ICECROWN | 49 | 36 | 27 | 23 | 135 |
| LOOTAPALOOZA | 49 | 36 | 27 | 22 | 134 |
| GILNEAS | 49 | 36 | 27 | 23 | 135 |

## Hall of Fame cards in GILNEAS (owner ruling W1-2, 2026-12-07)

These six Witchwood cards have engine set HOF (4): GIL_130 Gloom Stag, GIL_530 Murkspark Eel, GIL_692 Genn Greymane,
GIL_826 Baku the Mooneater, GIL_837 Glitter Moth and GIL_838 Black Cat. Their `Card.Set` is 4, so they reach the GILNEAS
pack only as `include` rows of the GILNEAS set in `data/formats/wild-v1.json`, each with its source.

The sources say retail moved them back:
- The Witchwood set page says they went to the Hall of Fame on 2019-04-09 and "returned to the set on March 30, 2021".
- Genn Greymane's card page says "The Regular version can be opened from" The Witchwood and Wild packs. Its patch
  history says "Moved from the Hall of Fame set to the The Witchwood set."

Sources: https://hearthstone.wiki.gg/wiki/The_Witchwood and https://hearthstone.wiki.gg/wiki/Genn_Greymane. Only Genn
Greymane's card page was read. The other five rest on the set page.

The owner ruled that today's retail Witchwood packs hold them: the GILNEAS pool includes all six (table above).

## Set gifts (owner ruling W1-1b, 2026-12-07)

The three excluded cards come to a save the way retail gave them (`LocalWildGifts` in `plugin/LocalProfile.cs`):
- Opening the first OG pack grants OG_280 C'Thun x1 and OG_281 Beckoner of Evil x2 (Normal), once per save.
- LOOT_357 Marin the Fox x1 (Normal) is granted once when LOOTAPALOOZA is opened, on the next load of a save.

Each gift adds copies only up to the playset, and its receipt (`WildGifts` in the save) stops it from repeating, also when
its set closes and opens again. The Normal copies of the three are not craftable, as their card pages say ("cannot be
crafted"). They are not disenchanted either, and their Golden copies are not crafted: no source read for this chunk gives
a Golden crafting rule for them, so that stays an owner question.

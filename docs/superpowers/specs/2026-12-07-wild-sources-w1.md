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

## Exposure (Task W1.3, run 2026-12-08)

Each set ran `bp.sh wildset <SET> 1` and `2` (30 games, both runs the same by `bp.sh same`), then `bp.sh wildcard`
rounds over the cards no game had played yet (seed base 9311000, then 9312000; each run twice and the same) until no
card was left unplayed. Every run had no fault, fallback, swallowed exception or snapshot failure. For a pack set the
run's `poolsha` is the set's `packPoolSha256` (the hash fair-packs `WildPools` reports). No set needed a deck-builder rule.

LOOTAPALOOZA and GILNEAS were run again after the harness learned to count a card that changes into another card in
hand (Unidentified items, Shifting Scroll, Chameleos): the form it became counts for the card it came from. The other
seven sets ran on the harness before that change. The change only adds counts, and those sets reached no unplayed card
without it.

### OG

```text
wildset   S set=OG cards=134 unplayed=16 games=30 faults=0 fallbacks=0 swallowed=0 snapshots=11 snapfail=0 poolsha=9c15ea40e49f400e73d94826d6e89f137daa164d725e9b1089b0103dda10b88c
wildcard  OG_042,OG_081,OG_113,OG_114,OG_120,OG_131,OG_133,OG_141,OG_152,OG_173,OG_229,OG_239,OG_300,OG_317,OG_338,OG_340
          S set=OG cards=16 unplayed=2 games=64 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=9c15ea40e49f400e73d94826d6e89f137daa164d725e9b1089b0103dda10b88c
wildcard  OG_141,OG_239
          S set=OG cards=2 unplayed=0 games=16 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=9c15ea40e49f400e73d94826d6e89f137daa164d725e9b1089b0103dda10b88c
```

### GANGS

```text
wildset   S set=GANGS cards=132 unplayed=14 games=30 faults=0 fallbacks=0 swallowed=0 snapshots=19 snapfail=0 poolsha=cd6f4d66b49c3899fce11604ac32902837bba9fcb0366d090dafd9abb8010123
wildcard  CFM_025,CFM_060,CFM_094,CFM_308,CFM_341,CFM_605,CFM_616,CFM_617,CFM_666,CFM_670,CFM_699,CFM_750,CFM_811,CFM_816
          S set=GANGS cards=14 unplayed=1 games=56 faults=0 fallbacks=0 swallowed=0 snapshots=4 snapfail=0 poolsha=cd6f4d66b49c3899fce11604ac32902837bba9fcb0366d090dafd9abb8010123
wildcard  CFM_308
          S set=GANGS cards=1 unplayed=0 games=8 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=cd6f4d66b49c3899fce11604ac32902837bba9fcb0366d090dafd9abb8010123
```

### UNGORO

```text
wildset   S set=UNGORO cards=135 unplayed=7 games=30 faults=0 fallbacks=0 swallowed=0 snapshots=102 snapfail=0 poolsha=66c05f3ea125f8cbb3d8c69546bb9b2d9ff0e9c08e02c712d1e4b59d584f42af
wildcard  UNG_058,UNG_086,UNG_211,UNG_812,UNG_852,UNG_900,UNG_952
          S set=UNGORO cards=7 unplayed=1 games=28 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=66c05f3ea125f8cbb3d8c69546bb9b2d9ff0e9c08e02c712d1e4b59d584f42af
wildcard  UNG_852
          S set=UNGORO cards=1 unplayed=0 games=8 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=66c05f3ea125f8cbb3d8c69546bb9b2d9ff0e9c08e02c712d1e4b59d584f42af
```

### ICECROWN

```text
wildset   S set=ICECROWN cards=135 unplayed=16 games=29 faults=0 fallbacks=0 swallowed=0 snapshots=22 snapfail=0 poolsha=e0bdfd73bb817f7c3b9d74ca63e900692235b3445e2e9cd9164c7667b7e4f7cc
wildcard  ICC_032,ICC_050,ICC_086,ICC_099,ICC_207,ICC_213,ICC_214,ICC_215,ICC_469,ICC_802,ICC_812,ICC_829,ICC_830,ICC_841,ICC_849,ICC_900
          S set=ICECROWN cards=16 unplayed=2 games=64 faults=0 fallbacks=0 swallowed=0 snapshots=4 snapfail=0 poolsha=e0bdfd73bb817f7c3b9d74ca63e900692235b3445e2e9cd9164c7667b7e4f7cc
wildcard  ICC_086,ICC_841
          S set=ICECROWN cards=2 unplayed=0 games=16 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=e0bdfd73bb817f7c3b9d74ca63e900692235b3445e2e9cd9164c7667b7e4f7cc
```

### LOOTAPALOOZA

```text
wildset   S set=LOOTAPALOOZA cards=135 unplayed=14 games=30 faults=0 fallbacks=0 swallowed=0 snapshots=24 snapfail=0 poolsha=8bf926d6e92cce5f2f7f1a65e793513577e49989da2e10ad33bd416460482244
wildcard  LOOT_118,LOOT_184,LOOT_203,LOOT_204,LOOT_209,LOOT_216,LOOT_357,LOOT_380,LOOT_410,LOOT_420,LOOT_511,LOOT_516,LOOT_539,LOOT_541
          S set=LOOTAPALOOZA cards=14 unplayed=1 games=56 faults=0 fallbacks=0 swallowed=0 snapshots=1 snapfail=0 poolsha=8bf926d6e92cce5f2f7f1a65e793513577e49989da2e10ad33bd416460482244
wildcard  LOOT_209
          S set=LOOTAPALOOZA cards=1 unplayed=0 games=8 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=8bf926d6e92cce5f2f7f1a65e793513577e49989da2e10ad33bd416460482244
```

### GILNEAS

```text
wildset   S set=GILNEAS cards=129 unplayed=12 games=28 faults=0 fallbacks=0 swallowed=0 snapshots=18 snapfail=0 poolsha=9103c6827a8feed51ad3854648c9a0851ff06db3b6c5d3c18303e3fbca8eabb6
wildcard  GIL_120,GIL_121,GIL_142,GIL_190,GIL_198,GIL_203,GIL_504,GIL_526,GIL_620,GIL_805,GIL_820,GIL_825
          S set=GILNEAS cards=12 unplayed=1 games=48 faults=0 fallbacks=0 swallowed=0 snapshots=1 snapfail=0 poolsha=9103c6827a8feed51ad3854648c9a0851ff06db3b6c5d3c18303e3fbca8eabb6
wildcard  GIL_504
          S set=GILNEAS cards=1 unplayed=0 games=8 faults=0 fallbacks=0 swallowed=0 snapshots=3 snapfail=0 poolsha=9103c6827a8feed51ad3854648c9a0851ff06db3b6c5d3c18303e3fbca8eabb6
```

### NAXX

```text
wildset   S set=NAXX cards=30 unplayed=5 games=19 faults=0 fallbacks=0 swallowed=0 snapshots=1 snapfail=0 poolsha=2d19ede439cdaaa83b574461bda862a7f2b44f2657b2f718d91da3b18514dd66
wildcard  FP1_009,FP1_010,FP1_013,FP1_027,FP1_030
          S set=NAXX cards=5 unplayed=1 games=20 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=2d19ede439cdaaa83b574461bda862a7f2b44f2657b2f718d91da3b18514dd66
wildcard  FP1_010
          S set=NAXX cards=1 unplayed=0 games=8 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=2d19ede439cdaaa83b574461bda862a7f2b44f2657b2f718d91da3b18514dd66
```

### BRM

```text
wildset   S set=BRM cards=31 unplayed=1 games=19 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=e33df7f272caf7aef021414a49c79fa5e23387b3389d535caa722806e78833b1
wildcard  BRM_029
          S set=BRM cards=1 unplayed=0 games=4 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=e33df7f272caf7aef021414a49c79fa5e23387b3389d535caa722806e78833b1
```

### KARA

```text
wildset   S set=KARA cards=45 unplayed=3 games=19 faults=0 fallbacks=0 swallowed=0 snapshots=5 snapfail=0 poolsha=e9868e1c7f30f93138184c08d3fc9779f8f15f49be3f74f6107c7cfcf8c7b778
wildcard  KAR_010,KAR_702,KAR_711
          S set=KARA cards=3 unplayed=1 games=12 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=e9868e1c7f30f93138184c08d3fc9779f8f15f49be3f74f6107c7cfcf8c7b778
wildcard  KAR_711
          S set=KARA cards=1 unplayed=0 games=8 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=e9868e1c7f30f93138184c08d3fc9779f8f15f49be3f74f6107c7cfcf8c7b778
```

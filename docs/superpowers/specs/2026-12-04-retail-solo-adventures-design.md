# Retail solo adventures: design

Status: draft for the owner's approval (2026-12-04); owner rulings of 2026-12-04 included (section 7). Research behind it: the scratchpad notes `adv/retail-structure.md`
(retail facts with sources, client DBF coverage, project coverage, gaps) and the native-loot spike (branch
`spike/native-loot`, proven on the owner's PC on 2026-12-04).

## 1. Intent

The owner wants to play the five retail roguelike solo adventures **exactly like retail**: Dungeon Run (Kobolds &
Catacombs), Monster Hunt (The Witchwood), Rumble Run (Rastakhan's Rumble), The Dalaran Heist (Normal and Heroic) and
Tombs of Terror (Normal and Heroic). Same structure, order, rules, screens and progression as retail; not "inspired by".
The combined Dungeon Run mode (all five folded into one run) stays as it is, alongside them.

The owner's standing rule applies throughout: copy documented retail behaviour; where retail is undocumented, never
invent: ask the owner (as for the card waves) or keep the gap open and say so.

## 2. Goals, non-goals, anti-goals

Goals
- Each adventure opens from the client's own Solo Adventures screen, on its own retail adventure (its AdventureDbId, mode,
  save keys, art, voice lines, boss card back) and plays every screen with the client's own UI: hero / shrine / chapter
  select, deck, Hero Power and treasure loadout, next-boss reveal, treasure, passive and loot picks, Bob's tavern, anomaly,
  run end, crowns.
- Retail run rules per adventure: rounds, boss pools per round, Health curve, pick timings, final-boss mana, tie retry,
  and each adventure's specials (Hagatha's Final Challenge with hero switching; Rumble's shrines, companions and shrine
  upgrades; Heist chapters, twists, Bob, anomaly mode, Heroic; Tombs chapters, persistent Plague Lord health, signature
  treasures, the Chapter V fixed-deck finale, anomaly mode, Heroic).
- Retail progression from a fresh-account start: every lock and unlock with its retail condition (chapters, Heroic,
  heroes, decks, Hero Powers, signature treasures, Jr/Sr upgrades, anomaly mode, Final Challenge), per-hero counters kept
  separately for Normal and Heroic where retail does, crowns. An owner switch unlocks everything.
- Retail rewards where the offline profile can hold them: card backs (the profile keeps owned card backs) and packs (the
  local collection opens packs); golden heroes or cards only where the profile supports them, else flagged.
- Real matches against the bosses with the fair AI, as the combined mode plays them.

Non-goals
- The fixed-story adventures (Naxxramas to Book of Mercenaries): a later, separate project.
- Purchasing: offline there is no store; every Heist and Tombs chapter is owned from the start (owner, section 7).
- Duels, Mercenaries or any other client mode.

Anti-goals (a failure even if it works)
- Any invented rule, boss pool, deck or reward presented as retail.
- Changing the combined mode's behaviour, its saves or its goldens.
- Anything that can reach Blizzard's servers or write the owner's retail save data (all save keys stay in memory or in
  SoloStone's own saves, as the spike does).

## 3. Constraints

- The client carries the adventure tables (ADVENTURE, ADVENTURE_DATA, WING, SCENARIO, ADVENTURE_MISSION, ADVENTURE_DECK,
  ADVENTURE_HERO_POWER, ADVENTURE_LOADOUT_TREASURES, ADVENTURE_GUEST_HEROES, GUEST_HERO, DECK, DECK_CARD...), readable at
  run time through GameDbf; the unlock rows carry `unlockGameSaveSubkeyId` + `unlockValue`. The client does NOT carry boss
  decks, which boss appears in which round, loot buckets, treasure timing or Health curves: we carry those, and only from
  retail sources or the owner.
- The client's dungeon-crawl screens build themselves from each adventure's server/client save keys (spike: LOOT 24/42;
  GIL 31/43, TRL 51/52, DAL 55/56 + Heroic 344/345, ULD 318/90 + Heroic 380/379). The plugin answers those keys from our
  run state in memory and records the client's own writes (picks, seen-VO flags).
- The engine already has the content: 48 LOOTA, 47 GILA, 9 TRLA champions + 27 shrines + 54 teammates, 74 DALA, 77 ULDA
  encounters, heroes, powers, twists, anomalies, signature treasures, Plague Lord damage, hero switching. Known content
  gaps are listed per adventure in section 6.
- The owner's client is a newer 37.0 build than the tested 254477; code that touches client types is compiled here against
  the owner's own reference DLLs and shipped through `dev-update`.
- Lean working rules (owner's): one agent per chunk, narrow checks while working, full suites and one review at the end
  of each adventure.

## 4. Approaches (decided by the owner on 2026-12-02)

1. **The client's own adventure screens, driven offline (chosen).** Each adventure runs on its retail screens; the plugin
   answers the save keys and hooks the picks and Play. Retail by construction because it is Blizzard's UI; the risk (how
   much server traffic must be answered locally) was retired by the spike: next boss, treasure and loot screens,
   transitions and picks all work offline.
2. The plugin draws look-alike screens: full control, never exactly retail, much UI work. Rejected.
3. Restyle the current stand-in popups: smallest, does not meet "exactly like retail". Rejected.

## 5. Design

### 5.1 Shared native dungeon-crawl driver
A generalisation of the spike, one per adventure session:
- **Entry.** The client's Solo Adventures screen lists the five adventures (the client's own adventure chooser, fed the
  adventure rows the plugin allows); choosing one enters its AdventureDbId and mode (5, Heroic 7, Final Challenge 6).
  Fan-made modes keeps opening the combined mode.
- **Save keys.** For the active adventure and mode only, the driver answers the server/client key requests from the run
  and progress state (section 5.3) and keeps the client's writes in memory, mirroring them into SoloStone's saves. Every
  other key request is refused as today. Nothing is written to the client's on-disk cache.
- **Loadout.** Hero / shrine / chapter select and the deck, Hero Power and treasure loadout use the client's own rows
  (ADVENTURE_DECK etc.) with their locks from our progress counters; the existing picker code (hero tray, playmat
  loadout, detached records) is reused where it already does this for the borrowed Heist.
- **Between bosses.** Treasure, passive and loot picks, Bob's tavern, shrine and companion picks, anomaly offer: written
  as the keys the client reads (spike: TREASURE_OPTION, LOOT_OPTION_A/B/C, PLAYER_CHOSEN_*), picks taken from the
  client's own OnRewardOptionSelected and save writes.
- **Play.** Play starts a real local match (the existing match start used by the combined mode) against the round's boss
  with the run's deck, Hero Power, treasures and Health; the result returns to the playmat (win: next pick state; loss:
  run over with the client's own end screen; tie: retry where retail retries).
- **Run end and crowns.** The client's run-complete banner, crowns per hero/class, reward grants (5.4).

### 5.2 Per-adventure run definitions (data)
One data file per adventure (alongside `data/dungeon-run/`), carried by us and sourced: rounds and boss pools per round,
the final boss rules, Health curve, starter decks where the client lacks them, pick timings (passives after 1/5,
treasures after 3/7; Rumble: companions after 2/4, neutral passive after 6, shrine upgrades), loot buckets per class /
hunter / shrine, treasure pools, Bob offers and Gold, twist per chapter, anomaly pools, Plague Lord health. Each value
cites its source (wiki page, Blizzard article, client row or owner ruling). Missing values block that adventure's release
until the owner rules, as for the card waves.

### 5.3 Run and progress state
- **Run state** per adventure and mode (one active run each, as retail): hero, deck, power, treasures, defeated bosses,
  Health, pending offers, persistent Plague Lord damage, Final Challenge hero-switch state. Saved in SoloStone's saves so a
  run survives a restart.
- **Progress** per adventure: chapter completion (Normal / Heroic), counters per hero (Normal and Heroic separately where
  retail does: bosses defeated per hero, the Heist power counters, Tombs Plague Lord kills and damage, signature-treasure
  counters), crowns, Final Challenge gate, anomaly-mode gate, rewards granted. Exposed to the client through the same
  subkeys the client's unlock rows name, so its own lock icons and "new" markers are right.
- **Unlock everything** (owner switch): all progress gates read as met; rewards are not granted by it.

### 5.4 Rewards
Card backs into the profile's owned card backs. Packs of sets the offline collection cannot open (Kobolds &
Catacombs, The Witchwood, Rastakhan's Rumble, Rise of Shadows, Saviors of Uldum, Golden Classic: today only current
Standard sets and Legacy open) are recorded as owed rewards and shown to the owner, never swapped for other packs (owner,
2026-12-04). Golden heroes or cards (e.g. golden Zayle for owning all five Heist chapters, which is met from the start)
are granted only if the profile can hold them, else recorded as owed in the same way.

### 5.5 Combined mode
The combined mode's treasure and loot picks move onto the same driver (it already enters through the borrowed Heist
adventure), replacing the stand-in popups the owner reported. Its anomaly choice moves onto retail's own Anomaly Mode
control: in retail the player turns Anomaly Mode on with the button above Start before each chapter, and it adds one
extra twist to that chapter (owner, 2026-12-04). The combined mode's per-act "Choose a rule" popup becomes that button,
and the anomaly then shown is the one the combined mode's rules draw. Its rules, saves and goldens do not change, and it
keeps its own SoloStone saves separate from retail Heist progress.

## 6. Per-adventure scope and known gaps

- **Dungeon Run (LOOT 414).** 9 classes (no Demon Hunter, Death Knight), one fixed 10-card starter per class, class Hero
  Power, 8 rounds from 48 bosses, Health 15 +5 per win, passives after 1 and 5, treasures after 3 and 7, final boss with 2
  extra Mana, loss ends the run, crown per class, Candle King card back for all nine. Gaps: boss pool per round and boss
  rarity, treasure pools per round.
- **Monster Hunt (GIL 423).** Four hunters, 10-card starters, Health 10 +5, 11 loot buckets per hunter, round boss tables
  (partly found), boss treasure drops; Final Challenge (mode 6) after winning with all four hunters: Hagatha 100 Health,
  hero switching, Monster Hunter card back. Gaps: Toki's Temporal Loop (GILA_900p, previously rejected), three partial boss
  tokens, the plain run's last-round table, hunter Health in the Final Challenge.
- **Rumble Run (TRL 432).** No hero select: pick one of three shrines (27, tiered), Rikkar Health 20 +5, one boss per other
  class with tiered shrines and deck sizes 10/13/17/28/30, companions after 2 and 4, neutral passive after 6, shrine
  upgrades, loss/retry shrine rule, final bosses +1/+2 Mana. Gaps: TRLA_065p Steady Throw, companion and passive pools,
  boss order per class, unlock rules (none found).
- **Dalaran Heist (DAL 438, Normal + Heroic).** Hero first, then chapter; 5 chapters (V has 12 bosses incl. four fixed
  finals), twist per chapter, Health 10 +5, Bob's tavern between 3-4 and 5-6 (2 Gold), boss Mana 1/2/3 in rounds 6-8,
  heroes unlocked by chapter (all chapters are owned from the start; the research step confirms whether retail ties a
  hero to owning or to completing its chapter, and that rule applies), 4 decks (free, 5, 10, 15 bosses) and 3 powers per class with counter unlocks, Anomaly Mode
  (unlocked once all five chapters are unlocked, so from the start here; turned on by the player with the button above
  Start before each chapter; adds one extra twist), Heroic per chapter after completing it on Normal, card backs Prize of Shadows / Got Away with
  It!, packs per chapter milestones. Gaps: Bolan, DALA_501, DALA_740, DALA_857, DALA_BOSS_61t; Heroic boss differences;
  Health tiers; Bob offer lists.
- **Tombs of Terror (ULD 513, Normal + Heroic).** Four dual-class explorers unlocked by chapter, 4 decks (free, 8, 16, 24),
  3 powers, 6 signature treasures with counter unlocks and Jr/Sr upgrades, chapters I-IV ending on a Plague Lord with
  persistent health, Chapter V straight to Tekahn with the fixed deck "The Magician", Bazaar Bob (2-3 Gold, 3-5 offers),
  Anomaly Mode (as for the Heist: unlocked with all five chapters, so from the start; the button above Start), Heroic, card backs Titanic Tasks / Tomb Invader. Gaps: ULDA_607, Jythiros, the Health curve, Plague Lord
  health per chapter, Heroic differences.

Every gap is closed by further research or an owner ruling before that adventure counts as finished; until then it is
listed in the adventure's handoff section, never filled by a guess.

Content rules for every adventure (owner, 2026-12-04):
- The encounters and abilities left out in earlier phases are built in their adventure's batch: Toki's Temporal Loop
  (GILA_900p) and the partial GILA tokens, Commander Bolan, DALA_501 Cheerful Spirit, DALA_740 Wondrous Wisdomball,
  DALA_857 Glittering, DALA_BOSS_61t Phase Spider, ULDA_607 House Special, Jythiros (a decision by the non-current player
  inside a match: engine, match flow and test-harness work).
- Boss decks are restored to the retail lists: decks marked `extended`, `substituted` or `curated` in
  `data/dungeon-run/encounters-v1.json` (about 143 of 255, incl. all 9 Rumble and 27 of 77 Tombs decks) are rebuilt from
  sources, scripting any missing card; a list that cannot be found anywhere goes to the owner for a ruling. The same for
  player decks from the client's DECK rows.
- The version that counts is retail's final patched state (also what the client data reflects).

## 7. Decided by the owner

- Approach 1 (native screens), spike first (done, 2026-12-04).
- The five roguelike adventures first; the fixed-story adventures later.
- Keep the combined mode.
- Retail progression from a fresh start, plus an unlock-everything switch.
- Faster test loop: `dev-update` (shipped 2026-12-03).
- 2026-12-04: build the previously rejected encounters; restore authentic boss decks; all Heist and Tombs chapters owned
  from the start; unopenable reward packs recorded as owed; Anomaly Mode is retail's player-toggled button (combined mode
  too); retail's final patched state.
- Process (my call, accepted): each adventure starts with a research step that collects every owner question in one
  batch; an adventure may go to the owner's live test with gaps marked, and the next may start while rulings are pending;
  none counts as finished until its gaps are closed.

## 8. Left to the builder

Code layout, how the driver is split between the existing picker and new files, the save format of run and progress
state, the data file format, test structure (engine-level run tests with the fair AI per adventure; live checks by the
owner through `dev-update`), and the order of work inside an adventure.

## 9. Order of work

0. Per adventure, before building: a research step (sources for every value, authentic deck lists) that ends with one
   batch of owner questions.
1. Shared driver + Dungeon Run end to end (real matches, crowns, Candle King).
2. Combined mode's picks on the driver.
3. Monster Hunt with the Final Challenge.
4. Rumble Run.
5. Dalaran Heist (chapters, Heroic, anomaly mode, unlock ladders, Bob).
6. Tombs of Terror (chapters, Heroic, Plague Lords, signature treasures, Chapter V).
Each ends with the full suites, one review, a push and the owner's live test before the next starts.

# Standard history research notes (compiled 2026-12-18)

Data file: standard-history.json (keys: sources, set_table, mini_sets, years, releases, balance_changes, since_37_0).

## Sources
All numbers come from hearthstone.wiki.gg (Patches, Balance_changes, Card_changes, Hall_of_Fame, Year_of_the_* pages, and per-patch pages `Patch_<ver>.<build>`), the Blizzard Year of the Scarab blog (hearthstone.blizzard.com/en-us/news/24243444) and an outof.games rotation table used only as a cross-check. The only fetch tool was WebFetch (summarised pages), so values were relayed through a summariser; spot-check before relying on a single number.

## Coverage of balance_changes
- Complete (every Constructed change on the patch pages, Standard + Wild): 2020-01 through 2026-09 (patches 16.0.8 ... 36.4.2), plus 2019-12-19. Format field is "standard"/"wild" only where the wiki said so; otherwise "unspecified".
- Partial: 2016 (only 5.0.0), 2017 (none, only text-only 9.0.0 changes skipped), 2018 (10.2.0, 11.0.0 only), 2019 (15.0.4 only; 14.0.0, 14.6.0 and the 2019 hotfixes had no retrievable card tables). Balance patches for 2016-2019 are largely MISSING; builds for most of those patch pages could not be found.
- Patches with no Constructed card changes (BG/bug-fix only) were skipped.
- card_id is null everywhere: the wiki text did not give ids.
- "Bans" (Standard temporary bans: The Jailer 2023-10-03, Pyrotechnician 2023-12-19, Splish-Splash Whelp 2024-07-08, plus Wild-only bans) are recorded as before=legal / after=banned entries.
- Billing note: dust-refund eligibility is not recorded.

## since_37_0
37.0.0 is dated 2026-10-13 on the wiki (set live 2026-10-20), not September; the 36.6.0 pre-order build is 2026-09-15. Entries: 36.6.3 (2026-10-01, may predate snapshot), 37.0.2 (2026-11-03, 24 Standard + 7 Wild entries), 37.2.2.260263 (2026-12-10), 37.2.2.260747 (2026-12-15, Arcane Seal 4->5 mana; format not stated). 37.0.1 (2026-10-19 server hotfix) and 37.2.0 (2026-12-01) contents not seen; 37.0.2 page was read only to character 100000 of 120000 so the end of its list may be cut. Nothing was found after 2026-12-15.

## Uncertain points
- Release dates: expansion dates come from wiki Year pages; mini-set and some adventure dates are patch dates (date_source in mini_sets). Knights of the Frozen Throne 2017-08-10 is from memory (wiki conflicting). Fall of Ulduar, Delve into Deepholm, Dr. Boom, Travel Agency, Heroes of StarCraft, Embers, Day of Rebirth, Echoes, Restoration, Azeroth's Most Wanted have no stated release date; patch date used.
- Set codes for sets after Perils in Paradise (EMERALD_DREAM, THE_LOST_CITY, TIME_TRAVEL, CATACLYSM, VIOLET_HOLD, BLACK_EMPIRE) and mini-set codes are guesses; check against the engine. Parent set of mini-sets Embers, Day of Rebirth, Echoes, Restoration, Azeroth's Most Wanted is inferred from timing (they rotate with the year's expansions).
- Year of the Kraken: BRM/TGT/LOE start dates are approximate and only matter for the pre-2017 window.
- Core set card lists were NOT retrieved for Hydra, Wolf, Pegasus and Raptor refreshes (only counts for Hydra: 57 out, 72 in). Gryphon (235 cards, composition) and Scarab (290 cards, named adds/removes) are described in releases.notes. The Core/<Year> wiki pages would give full lists.
- 2019-07-01 Basic changes: direction of Vanish/Mind Blast wording is ambiguous on the wiki.
- Several older entries show wiki "old -> new" that look inverted or odd (e.g. Corridor Creeper "5 -> 2 attack", Faceless Corruptor 5 -> 4, 2016 Arcane Golem). Treat 2016-2019 as unverified.
- Hall of Fame 2021: wiki says Hall of Fame set removed with Core; Basic/Classic to Legacy (Wild).
- Event set / free event cards are Standard-legal but not enumerated.
- Wild-only items (Caverns of Time 2023-08-31, Twist format 2023-06-27, Wild reverts 2026-03-10) did not change Standard but are listed where relevant.
- Hearthstone year naming: wiki Standard page says "Year of the Scarab" is current. The outof.games table has Pegasus/Wolf rotating sets swapped; wiki used.

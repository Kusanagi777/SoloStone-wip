# Retail delta 37.0 -> 37.2.2

What changed on retail between the engine's card data (37.0, build 254477, `facts/violet-hold-2026-09.json`) and retail
37.2.2 (hsdata build 260747), and how the engine plays it. Patches: 37.0.2 (2026-11-03), 37.2.2.260263 (2026-12-10),
37.2.2.260747 (2026-12-15; its one change, Arcane Seal, is not a card in the engine's data).

- **numbers**: cost, attack, health, quest totals and other printed numbers. One dated entry each in
  `engine/SabberStoneCore/src/CardSets/Client/RetailBalance.cs` (`RetailBalance.Entries`, 34 entries), applied at card
  load right after `RebalancedCore2026.Apply`. Each entry checks the 37.0 value before it writes the retail one.
- **behaviour**: a change inside an effect, made in the card's script with a comment naming the patch.
- **typography**: wording, capitals, `&` layout marks, or client-only metadata tags the engine does not read. No change.

The client on the PC stays 37.0: it shows its own (old) card text, while the numbers the engine sends as tags show the
retail values. `Card.Text` keeps the 37.0 text; `RetailBalance.ApplyRetailText()` switches it to the retail text
(`RetailBalance.TextEntries`, 56 entries) when asked.

Counts: 24 numbers, 28 behaviour, 31 typography (83 entries, 53 collectible). Checked by
`tests/engine-proof/RetailBalanceProof.cs` (`--retail-balance-only`).

Dates come from the patch notes (`since_37_0` in the rewind research). `*` marks an entry whose own name is not in those
notes: a token or enchantment takes its parent card's patch, and anything else is dated 37.0.2 by default (only
Tricksy Improviser's Health 4 -> 3 is a number change dated that way).

Not done: Necromancy (TB_KTRAF_HP_KT_3), a Tavern Brawl hero power the engine does not implement. The offline pool
catalog (`OfflinePoolCatalog.xml`) still lists the 37.0 client numbers, so cost and attack filters of random pools read
37.0 values for the changed cards.

| Id | Name | Kind | Patch | What changed |
|---|---|---|---|---|
| BE_005 | Ritual of Excess | typography | 37.0.2 (2026-11-03) * | Client metadata tag 2589 added; no rules change. |
| BE_008 | Mogu Warmaster | typography | 37.0.2 (2026-11-03) * | "neutral" capitalised. |
| BE_009 | Mastermind Yogg-Saron | numbers | 37.2.2.260263 (2026-12-10) | Cost 9 -> 10. |
| BE_012 | Dark Deacon | behaviour | 37.0.2 (2026-11-03) | Battlecry needs 1 held Shadow spell (was 2): tag 2 (TAG_SCRIPT_DATA_NUM_1) 2 -> 1, read by DarkDeacon.cs. |
| BE_013 | C'Thun, Eye of the Empire | behaviour | 37.0.2 (2026-11-03) | Abilities quadrupled (were tripled): CthunRules.AllAbilitiesMultiplier = 4; client tooltip tag 4911 added (not sent). |
| BE_013t1 | Wrath of C'Thun | behaviour | 37.0.2 (2026-11-03) | Wrath of C'Thun: 6 missiles (were 7), 24 quadrupled (were 21); Ritual of C'Thun (BE_726) triggers the same 6. |
| BE_013t2 | Domain of C'Thun | behaviour | 37.0.2 (2026-11-03) | Domain of C'Thun: +2/+2 (was +2/+3), +8/+8 quadrupled (was +6/+9). |
| BE_013t2e1 | Abhorrent | behaviour | 37.0.2 (2026-11-03) * | Abhorrent enchantment +2/+2 (was +2/+3), CthunAbilities.cs. |
| BE_013t2e2 | Abhorrent | behaviour | 37.0.2 (2026-11-03) * | Abhorrent enchantment +8/+8 (was +6/+9), CthunEyeOfTheEmpire.cs. |
| BE_013t3 | Glare of C'Thun | behaviour | 37.0.2 (2026-11-03) * | Glare of C'Thun: quadrupled 20 damage (was 15 tripled); base 5 unchanged. |
| BE_013t4 | Servants of C'Thun | behaviour | 37.0.2 (2026-11-03) | Servants of C'Thun: two 2/2 Fanatics (were 2/3), 8/8 quadrupled (were 6/9). |
| BE_013t5 | Faceless Fanatic | numbers | 37.0.2 (2026-11-03) * | Faceless Fanatic Health 3 -> 2. |
| BE_013t6 | Glare of C'Thun | behaviour | 37.0.2 (2026-11-03) * | Glare of C'Thun (on-board copy): quadrupled 20 damage (was 15). |
| BE_017 | N'Zoth, Dream's End | typography | 37.0.2 (2026-11-03) * | "Cost" -> "Costs". |
| BE_036 | M.O.T.H.E.R. | numbers | 37.0.2 (2026-11-03) | Cost 9 -> 10. |
| BE_055 | Archaedas | typography | 37.0.2 (2026-11-03) * | "cost" capitalised. |
| BE_085 | Ritual of Summoning | numbers | 37.0.2 (2026-11-03) | Text only: its C'thraxxi are 2/4 (the token BE_085t carries the numbers). |
| BE_085t | C'thrax Brute | numbers | 37.0.2 (2026-11-03) * | C'thrax Brute: Cost 4 -> 3, Attack 3 -> 2, Health 5 -> 4. |
| BE_093 | Mindrot Subjugator | typography | 37.0.2 (2026-11-03) * | Client metadata tag 2589 added; no rules change. |
| BE_143 | Amitut, Keeper of Amitus | typography | 37.0.2 (2026-11-03) * | "Cast when Drawn" -> "Casts When Drawn"; client metadata tag 2589 unchanged. |
| BE_143t2e | Amitut's Blessing | typography | 37.0.2 (2026-11-03) * | "Cast When Drawn" -> "Casts When Drawn". |
| BE_207 | Unstable Prototype | behaviour | 37.0.2 (2026-11-03) | Deathrattle gives minions in hand +1 Attack (was +1/+1); text markup tidied. |
| BE_207e | Power Up | behaviour | 37.0.2 (2026-11-03) * | Power Up enchantment +1 Attack (was +1/+1), UnstablePrototype.cs. |
| BE_221e2 | Aberrant Power | typography | 37.0.2 (2026-11-03) * | Client tag AURA (362) removed from the enchantment; the engine does not read it. |
| BE_222 | Elder Word: Manifest | behaviour | 37.0.2 (2026-11-03) | Summons two Voidwings (was one), ElderWordManifest.cs; repeats likewise. |
| BE_222t | Voidwing | numbers | 37.0.2 (2026-11-03) * | Voidwing: Cost 5 -> 3, Attack 5 -> 3, Health 5 -> 4. |
| BE_227 | Blade of The Black Empire | typography | 37.0.2 (2026-11-03) * | "fatigue" capitalised. |
| BE_285 | Grafted Knight | numbers | 37.0.2 (2026-11-03) | Health 3 -> 4; Blood rune cost (2196) 2 -> 3. |
| BE_349 | Eyemaul | numbers | 37.2.2.260263 (2026-12-10) | Text only: its Elementals are 2/1 (the token BE_349t carries the number). |
| BE_349t | Tremoring Elemental | numbers | 37.2.2.260263 (2026-12-10) * | Tremoring Elemental Health 2 -> 1. |
| BE_552 | Flamespitter | numbers | 37.0.2 (2026-11-03) | Attack 2 -> 3. |
| BE_553 | Tinker | numbers | 37.0.2 (2026-11-03) | Cost 2 -> 1. |
| BE_557 | Setesh | numbers | 37.0.2 (2026-11-03) | Cost 7 -> 6, Attack 7 -> 6, Health 7 -> 6; client metadata tag 1932 added (not sent). |
| BE_721 | Aqir Goliath | behaviour | 37.0.2 (2026-11-03) | Battlecry draws 2 cards (was 1), AqirGoliath.cs. |
| BE_722 | Aqir Swarmer | behaviour | 37.0.2 (2026-11-03) | Cost 3 -> 4, Attack 4 -> 5, Health 2 -> 4 (RetailBalance); its two Larvae cost (0) (were 1-Cost), AqirSwarmer.cs / Larvae.cs. |
| BE_729 | Mawman Cultist | typography | 37.0.2 (2026-11-03) * | Client metadata tag 2589 added; no rules change. |
| BE_781 | Fetid Devourer | typography | 37.0.2 (2026-11-03) * | "rune" capitalised. |
| BE_784 | Y'Shaarj, Titan Bane | numbers | 37.0.2 (2026-11-03) | Cost 10 -> 9. |
| BE_999 | Power Tiger | typography | 37.0.2 (2026-11-03) * | Client metadata tag 1584 added; no rules change. |
| BT_781 | Bulwark of Azzinoth | typography | 37.0.2 (2026-11-03) * | Client metadata tag 2589 added; no rules change. |
| CAP_405t3 | Sentenced for Smuggling | behaviour | 37.0.2 (2026-11-03) | Sentenced for Smuggling steals 1 card (was 2), GodfatherKazakus.cs. |
| CAP_405t5 | Spurious Shiv | behaviour | 37.0.2 (2026-11-03) | Spurious Shiv gives +2/+2 (was +3/+3). |
| CAP_405t5e | Dubious Daggers | behaviour | 37.0.2 (2026-11-03) * | Dubious Daggers enchantment +2/+2 (was +3/+3), GodfatherKazakus.cs. |
| CAP_405t6 | Criminal Contract | behaviour | 37.0.2 (2026-11-03) | Criminal Contract summons three random 2-Cost minions (were 3-Cost); pool "trial-two-cost-minions". |
| CATA_581 | Decimation | numbers | 37.0.2 (2026-11-03) | Cost 6 -> 5. |
| CORE_BT_781 | Bulwark of Azzinoth | typography | 37.0.2 (2026-11-03) * | Client metadata tag 2589 added; no rules change. |
| CORE_EDR_003 | Falric | typography | 37.0.2 (2026-11-03) * | Client metadata tag 2589 added; no rules change. |
| CORE_REV_246 | Mysterious Visitor | behaviour | 37.0.2 (2026-11-03) | Reduction (2) (was (3)): plays as REV_246, whose enchantment REV_246e2 changed. |
| CORE_RLK_121 | Acolyte of Death | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tag 4533 removed). |
| CORE_SW_047 | Highlord Fordragon | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tag 4533 removed). |
| DINO_402 | Bat Mask | behaviour | 37.0.2 (2026-11-03) | Targets only a friendly non-Legendary minion, BatMask.cs. |
| DINO_410 | The Egg of Khelos | behaviour | 37.0.2 (2026-11-03) | Text only: the hatched Khelos has no Taunt (DINO_410t carries the change). |
| DINO_410t | Khelos | behaviour | 37.0.2 (2026-11-03) * | Khelos loses Taunt: RetailBalance entry TAUNT 1 -> none. |
| DINO_410t2 | The Egg of Khelos | typography | 37.0.2 (2026-11-03) | Text only (no Taunt in the reminder, "more times"). |
| DINO_410t3 | The Egg of Khelos | typography | 37.0.2 (2026-11-03) | Text only (no Taunt in the reminder, "more times"). |
| DINO_410t4 | The Egg of Khelos | typography | 37.0.2 (2026-11-03) | Text only (no Taunt in the reminder, "more times"). |
| DINO_410t5 | The Egg of Khelos | typography | 37.0.2 (2026-11-03) | Text only (no Taunt in the reminder). |
| FP1_025 | Reincarnate | behaviour | 37.0.2 (2026-11-03) | Non-Legendary target only: already in the engine (WildCardRebalances text and NaxxCardsGen targeting predicate); no change. |
| JAIL_321 | Tricksy Improviser | numbers | 37.0.2 (2026-11-03) * | Health 4 -> 3 (not in the patch notes; dated 37.0.2). |
| JAIL_380 | Smuggled Shovel | typography | 37.0.2 (2026-11-03) * | Client metadata tag 4546 added; no rules change. |
| JAIL_430 | Azalina Soulsever | typography | 37.0.2 (2026-11-03) * | Client metadata tag 5033 added; no rules change. |
| JAIL_444 | Sawbones | numbers | 37.0.2 (2026-11-03) | Cost 5 -> 6, Attack 5 -> 6. |
| JAIL_734 | Hellraiser | typography | 37.0.2 (2026-11-03) * | Text adds Taunt; the 37.0 data already had the TAUNT tag, so it already played with Taunt; no change. |
| LOOT_412 | Kobold Illusionist | behaviour | 37.0.2 (2026-11-03) | Summons the minion from hand and sets it to 1/1: already the engine's behaviour and text; no change. |
| MEND_801 | Resilient Savior | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tag 4533 removed). |
| REV_246 | Mysterious Visitor | behaviour | 37.0.2 (2026-11-03) | Reduction (2) (was (3)), via REV_246e2. |
| REV_246e2 | Mind Read | behaviour | 37.0.2 (2026-11-03) * | Mind Read: Costs (2) less (was (3)), Wave6L5ACardsGen.cs. |
| RLK_121 | Acolyte of Death | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tag 4533 removed). |
| SW_039 | Final Showdown | numbers | 37.0.2 (2026-11-03) | Questline total 4 -> 5 draws (QUEST_PROGRESS_TOTAL and its quest definition). |
| SW_039t | Gain Momentum | numbers | 37.0.2 (2026-11-03) | Questline total 5 -> 6 draws; the draw stages now remember six drawn cards (Wave5H7QuestCardsGen.cs DrawSlots). |
| SW_039t3 | Close the Portal | numbers | 37.0.2 (2026-11-03) | Questline total 5 -> 6 draws. |
| SW_047 | Highlord Fordragon | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tag 4533 removed). |
| TB_KTRAF_HP_KT_3 | Necromancy | behaviour | 37.0.2 (2026-11-03) * | Tavern Brawl hero power: the minion costs (3) less. Not implemented in the engine (no script), so not done. |
| TIME_030 | Divergence | numbers | 37.0.2 (2026-11-03) | Cost 5 -> 7. |
| TIME_713 | Time Adm'ral Hooktail | numbers | 37.2.2.260263 (2026-12-10) | Cost 5 -> 6. |
| TIME_720 | Soldier of the Bronze | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tags 4533, 4548, 4930 removed). |
| TLC_101e | Enraged | typography | 37.0.2 (2026-11-03) * | Client tag ENRAGED (212) added to the enchantment; the engine does not read it. |
| TLC_220 | Windswept Pageturner | typography | 37.0.2 (2026-11-03) * | "&" layout mark removed (client tag 4533 removed). |
| TLC_817 | Reach Equilibrium | numbers | 37.0.2 (2026-11-03) | Text only: both quests need 6 spells (components carry the totals; the wrapper's unused definition set to 6). |
| TLC_817t | Cleanse the Shadow | numbers | 37.0.2 (2026-11-03) * | Quest total 4 -> 6 Holy spells (QUEST_PROGRESS_TOTAL and its quest definition). |
| TLC_817t2 | Corrupt the Light | numbers | 37.0.2 (2026-11-03) * | Quest total 4 -> 6 Shadow spells (QUEST_PROGRESS_TOTAL and its quest definition). |
| TTN_071 | Sif | typography | 37.0.2 (2026-11-03) * | Tag SPELLPOWER (192) added in the client data; the engine already set it; no change. |
| WON_335 | Reincarnate | behaviour | 37.0.2 (2026-11-03) | Non-Legendary target only: plays as FP1_025 (reprint), so already enforced; checked by RetailBalanceProof. |

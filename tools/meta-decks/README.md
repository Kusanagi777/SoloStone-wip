# Meta-deck generator

Writes `data/npc/meta-decks-v1.json` (the meta-deck AI opponents, HANDOFF 3.19) and `meta-decks-v1-report.txt` from
`meta-decks.json`, the researched Standard meta decklists (2017-2026; `meta-decks.md` says where they come from and their
gaps). Nothing in either file came from a client: deck codes and source links only.

```sh
cd tools/meta-decks
dotnet run -c Release          # --repo DIR when run from elsewhere
```

It builds the engine (`engine/SabberStoneCore`) through a project reference; do not run it beside another engine build.
Deterministic: run it twice and the outputs are byte-identical. Never hand-edit the outputs.

For each entry with a deck code it decodes the deckstring, maps dbf ids to engine cards (`Cards.FromAssetId`), adds a
Fabled card's companions when the code leaves them out, and drops the deck (with the reason in the report) when a card is
unknown, not implemented or not collectible, a card belongs to another class (Tourists are not supported by deck
building), a copy limit or the deck-size rule fails, or the engine's deckbuilding rules refuse its sideboards. Kept decks
get the library schema (admission `meta`, origin `meta:<snapshot date>`, `tags.archetype` = the plan) and an `era` block:
era name, snapshot date, plan, `legalAt` (every `RewindFormat` point at which each main-deck card is legal),
`standardToday` (today's Standard, `OfflinePoolPolicy.IsStandard`) and `wild` (`WildFormat.IsWildLegal`). Entries without
a code are listed in the report as archetype-only, never as decks. `tests/npc-world --meta-decks` checks the output.

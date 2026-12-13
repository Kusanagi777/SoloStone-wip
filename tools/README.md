# tools

Maintainer tools. Each one says what it does in its own help (`--help`) or its folder's README. This page covers the one
that needs more than that.

## gen_card_facts.py: regenerate the card files

Writes `facts/<meta>.json` and its 13 locale files `facts/<meta>.<locale>.json` (schema: [facts/README.md](../facts/README.md)).
Python 3, standard library only. Generation is offline and deterministic: the same inputs give the same bytes, and
`--check` compares instead of writing (exit 1 on any difference, 2 on a bad input).

Inputs. The generator refuses any file whose SHA-256 is not the one the overrides file pins.

| Input | What it gives |
|---|---|
| `--base-defs`: HearthSim hsdata `CardDefs.xml`, tag 38377 | the base rows (`cards`) in file order, and their translations |
| `--build-defs`: hsdata `CardDefs.xml`, tag 254477 (client 37.0.0.254477) | the overlay, the drift file's `clientRows`, the spell school of older base rows, the 30 appended base rows, the other translations. Its SHA-256 is the locale files' `overlayLocaleSha256` |
| `facts/generator/<meta>.json` (committed) | what no public export holds: the id lists (appended rows, overlay rows, snapshots, reprints, the engine's retail-text ids) and `patches`, the frozen difference per row between the generator's rules and the shipped row. No card text, only ids, tags and whitespace |
| `facts/drift/<meta>.json` (committed) | `clientRows` |
| `--client-export cards.json.gz` (optional, private) | with `--check`: proves the overlay and client rows against the client export they were first made from (its SHA-256 is `exportSha256`) |

The patches are of two kinds. On the appended rows they are hand data: the maintainer carried those cards into the base build
with tags in their own order. Everywhere else they are where the private client export encodes a card differently from
hsdata 254477: explicit zero-valued tags, trailing spaces that hsdata trims, referenced tags that hsdata has as tags or not
at all, a few tag values, and the card set of five cards that hsdata files under INVALID. The overrides file's
`_comment` and the generator's docstring list every rule.

### Regenerate or check the shipped files

```sh
python3 tools/gen_card_facts.py --fetch data/hsdata      # once: downloads both CardDefs.xml (about 93 MB) and checks their SHA-256
python3 tools/gen_card_facts.py --base-defs data/hsdata/38377/CardDefs.xml --build-defs data/hsdata/254477/CardDefs.xml --check
python3 tests/run.py --suite facts-generator             # the synthetic tests; with data/hsdata present, also the full --check
```

`--fetch` is the only step that uses the network (`raw.githubusercontent.com`). Behind a proxy that re-signs TLS, point
`SSL_CERT_FILE` at its CA bundle. `data/hsdata/` is git-ignored. Without `--check` the generator writes into `facts/` (or
`--out DIR`). The shipped files are frozen once a meta ships (facts/README.md), so on a shipped meta only `--check` is
expected to be run; it takes a few seconds.

### A new build or a new meta

A shipped meta never moves to a new build: a new client build is a new meta, with its own files.

1. Find the hsdata tag of the client build (hsdata tags are build numbers). Download its `CardDefs.xml` and take its SHA-256.
2. Copy `facts/generator/<old meta>.json` to `facts/generator/<new meta>.json`. Set `meta`, and `sources.build` (`tag`, `build`
   as the client reports it, `label` "hsdata <tag>", `sha256`). Keep `sources.base` unless the base build changes too. Set
   `exportSha256` to the client export you build the overlay from, if any.
3. Edit the id lists: `overlay` (the cards the meta adds over the base), `snapshots`, `reprints`, `appended`, `retailText`. Start
   `patches` empty (`{"base":{},"overlay":{}}`): a new meta takes the rules' rows as they are. Create `facts/drift/<new meta>.json`
   with its `clientRows` (facts/README.md, "Drift file").
4. `python3 tools/gen_card_facts.py --meta <new meta> --base-defs ... --build-defs ... --out /tmp/new-meta`, review the rows, then
   write into `facts/`. The engine, the plugin and the launcher name the meta's files (`SabberStoneCore.csproj`,
   `plugin/OfflineProbe.csproj`, `LocalizedCardText.Meta`, the launcher tests): a new meta changes those too.
5. Commit the overrides file with the card files, so `--check` and the `facts-generator` suite hold them together.

### Adding cards to a shipped meta (waves)

A shipped file only gains rows with the owner's approval (facts/README.md lists each exception). Such an addition is a wave, and
it is recorded in the overrides file, never by hand in the card file:

1. Add the new ids to `overlay`. A reprint whose original is not its id without `CORE_` (a Classic-format `VAN_` copy, a hidden Core
   copy, a set reprint, or a copy of a Core card that is itself an overlay row) goes into `reprintOf` as `"<id>":"<original id>"`;
   the generator writes `originalId`/`originalDbf` from that original's row. A card with keyword text only needs no entry.
2. Append `{"wave":N,"approved":"<date>","ids":[...]}` to `waves`: every id the wave makes playable, sorted, including a row the
   file already had that only gains a script. The generator refuses an id that is no card row or that an earlier wave already lists.
   A row added only for a wave card's token, Choose One option or enchantment goes into `overlay` but not into `waves` (nobody puts
   it in a deck); the engine lists it beside the wave (`AddedCards.Wave2Support`), so it is as new to the keyed tables as the cards.
3. Regenerate (above), check that the card file and the 13 locale files only gain lines (the row before the end of each list gains
   its comma), and run `--check`. New rows take the rules' rows as they are: they have no patch, so with the private client export
   `--check --client-export` reports them until the export-side patches are derived for them (`--derive-patches` against a card
   file written from the export).
4. In the engine, add the same ids to `CardSets/Client/AddedCards.cs` and wire each one (a reprint gets its original's behaviour
   through `Reprints`, or `AddedCards.PriorRowReprints` for a row the file already had; a keyword-only card an empty `CardDef`). The engine-proof suite checks that the two id lists agree, that no
   wave card enters a frozen pool, a Dungeon Run list or the snapshot keys of the cards before it, and that each reprint plays as
   its original.

`--derive-patches` rewrites the overrides file's `patches` so that the rules reproduce the card file in `--out` exactly as it
is. Use it only to accept a reviewed, owner-approved change of a shipped file (facts/README.md lists the two so far), and
review the overrides diff: whatever the card file says becomes a patch. `--write-subset DIR --ids FILE` writes both inputs cut
down to some ids as normalized JSON (the generator reads such a subset as `--base-defs`/`--build-defs`), for debugging a few
rows. Never commit that output: it is Blizzard card data in every locale, which no licence here covers (hsdata has no licence;
hearthstonejson.com says its data is Copyright Blizzard Entertainment, All Rights Reserved), and NOTICE section 5 limits the
repository's card data to `facts/`. The test suite therefore runs its always-on tier on made-up cards.

## retail_unlocks.py: the retail-to-combined unlock mapping

`python3 tools/retail_unlocks.py` writes `data/dungeon-run/retail-unlocks-v1.json`, which retail adventure progress opens
which combined Dungeon Run unlock key (combined Wild run spec D8). Run it after a change to `data/retail-adventures/*.json`,
`run-v1.json` or `pool-v1.json`; `--check` compares instead of writing. It stops on anything it cannot map. The verify suite
`wild/c-run-rewards` checks the file against the data (`RetailUnlocks.Validate`) and every row's predicate.

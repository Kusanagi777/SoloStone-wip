# NPC-AI table generator

Replaces upstream's missing `hs ai death-values --write` and `hs ai trigger-values --write` (the file headers and the
sync tests' messages name them; the `hs` tool is in neither this repository nor upstream 0.4.0).

Writes the two generated NPC-AI tables:

- `plugin/Npc/DeathValueData.cs`: `DeathProbe.Generate()` (plugin/Npc/DeathMeasure.cs), one row per card with a
  Deathrattle, Reborn or another death effect, measured on the canonical kill board over its 8 seeds.
- `plugin/Npc/TriggerValueData.cs`: `TriggerProbe.Generate()` and `TriggerProbe.ArmingHeroPowers()`
  (plugin/Npc/TriggerMeasure.cs), the board-trigger rows and the hero powers that arm the hero.

Both are generated; never edit them by hand. The sync tests in `tests/ai-golden` (`DeathValueTests` and
`TriggerValueTests` `.TestTableMatchesTheCardSet`) run the same probes and fail when a shipped row differs, so after an
engine or card change that moves a row, run this tool and commit the tables with the change.

## Run

```sh
cd tools/ai-table-gen
dotnet run -c Release
```

It compiles the same plugin sources as `tests/ai-golden/GoldenTests.csproj` and builds the engine
(`engine/SabberStoneCore`, net10.0) through a project reference; the probes then run in a few seconds. The engine's `obj\`
folder is shared with every other engine build; do not run two engine builds at the same time.

| Option | Default |
|---|---|
| `--repo DIR` | the folder above this one that holds `plugin/` and `engine/` |
| `--out DIR` | `plugin/Npc` of the repository |
| `--check` | write nothing; exit 1 when a table in `--out` differs from what the probes give now |

The output is deterministic: the same tree gives byte-identical files (UTF-8 without BOM, LF line endings). The death
table's `Holders` line is carried over from the compiled `DeathValueData`: no probe computes it, and the sync test does
not check it. Run on the upstream 0.4.0 tree, the tool reproduces upstream's shipped tables byte for byte.

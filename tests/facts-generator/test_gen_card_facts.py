"""tools/gen_card_facts.py rebuilds the card file and its locale files (facts/README.md, "How the files are generated").

Two tiers in one suite (tests/run.py --suite facts-generator):
- Always: a synthetic meta (made-up cards written as CardDefs.xml into a temporary folder, with its own overrides and drift
  file) goes through the command line and every rule is checked on the rows and locale entries it gives: a plain base row,
  the spell-school insertion, a client row (weapon durability, dropped zero tags, kept card set, a patch), appended rows
  (layout rule and a hand tag list), overlay rows (sorted tags, [321,0], empty text, padding), a snapshot, a reprint, and the
  locale rules (fallback to the build export, excluded, missing, tokenMismatch, a match with the layout marks undone, retail
  text). Plus determinism, --check, the pin refusal, --derive-patches, --client-export and the key, layout and patch helpers.
  No Blizzard card data is committed for this tier: hsdata and HearthstoneJSON data is Copyright Blizzard Entertainment, All
  Rights Reserved (hearthstonejson.com), and NOTICE section 5 limits what the repository holds to facts/.
- With the full inputs: `--check` of every committed file against the two pinned hsdata CardDefs.xml files, a
  --derive-patches round trip, and the rows and locale entries of a 25-id subset (both exports cut down to SUBSET_IDS, in
  memory) byte for byte. The inputs are not in the repository; put them in data/hsdata/<tag>/CardDefs.xml
  (`tools/gen_card_facts.py --fetch data/hsdata` downloads them) or name the folder in SOLOSTONE_HSDATA. Without them those
  tests are skipped with a message saying so.
"""
import hashlib
import io
import json
import os
from pathlib import Path
import shutil
import sys
import tempfile
import unittest
from contextlib import redirect_stdout, redirect_stderr
from xml.sax.saxutils import escape, quoteattr

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
import gen_card_facts as gen  # noqa: E402

META = 'violet-hold-2026-09'
FACTS = ROOT / 'facts'
OVERRIDES = FACTS / 'generator' / (META + '.json')
DRIFT = FACTS / 'drift' / (META + '.json')
NBSP = ' '


def load(path):
    return json.loads(Path(path).read_text(encoding='utf-8'))


def run(argv):
    out, err = io.StringIO(), io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        code = gen.main([str(a) for a in argv])
    return code, out.getvalue() + err.getvalue()


# ------------------------------------------------------------------------------------------------------------ synthetic

TEST_META = 'test-meta'


def entity(card_id, dbf, tags=(), refs=(), name=None, text=None):
    parts = [f'<Entity CardID={quoteattr(card_id)} ID="{dbf}" version="2">']
    for number, values in ((185, name), (184, text)):
        if values is not None:
            body = ''.join(f'<{loc}>{escape(value)}</{loc}>' for loc, value in values.items())
            parts.append(f'<Tag enumID="{number}" name="X" type="LocString">{body}</Tag>')
    parts += [f'<Tag enumID="{n}" name="X" type="Int" value="{v}"/>' for n, v in tags]
    parts += [f'<ReferencedTag enumID="{n}" name="X" type="Int" value="{v}"/>' for n, v in refs]
    return ''.join(parts) + '</Entity>'


def card_defs(entities):
    return ('<?xml version="1.0" encoding="utf-8"?>\n<CardDefs build="1">\n' + '\n'.join(entities) + '\n</CardDefs>\n').encode('utf-8')


# Made-up cards. The base build, in file order:
BASE = [
    entity('T_PLAIN', 1, [(48, 2), (183, 2), (202, 5), (2000, 1)], [(217, 1)], {'enUS': 'Plain Bolt'},
           {'enUS': 'Deal $3 damage.', 'deDE': 'Verursacht $3 Schaden.'}),
    entity('T_ZERO', 2, [(48, 1), (202, 4), (330, 0)], name={'enUS': 'Zero Golem'}),
    entity('T_CLIENT', 3, [(48, 3), (183, 3), (187, 2), (202, 7)], name={'enUS': 'Old Axe'},
           text={'enUS': 'Old text.', 'deDE': 'Alter Text.'}),
    entity('T_FALLBACK', 4, [(48, 1), (202, 4)], name={'enUS': 'Scholar'}, text={'enUS': 'Draw a card.'}),
    entity('T_MISSING', 5, [(48, 1), (202, 5)], name={'enUS': 'Hush'}, text={'enUS': 'Silence a minion.'}),
    entity('T_TOKEN', 6, [(48, 1), (202, 5)], name={'enUS': 'Spark'}, text={'enUS': 'Deal $2 damage.', 'deDE': 'Verursacht $3 Schaden.'}),
    entity('T_RETAIL', 7, [(48, 1), (202, 5)], name={'enUS': 'Shield'}, text={'enUS': 'Gain 2 Armor.', 'deDE': 'Erhalte 2 Rüstung.'}),
    entity('T_SNAP', 8, [(48, 1), (202, 4)], name={'enUS': 'Snap'}, text={'enUS': 'Taunt', 'deDE': 'Spott'}),
    entity('T_ORIG', 9, [(48, 2), (202, 4)], name={'enUS': 'Original'}, text={'enUS': 'Rush', 'deDE': 'Ansturm'}),
]
# The client build: the same cards (some changed), the appended rows and the overlay.
BUILD = [
    entity('T_PLAIN', 1, [(48, 2), (183, 2), (202, 5), (1635, 2)], [(217, 1)], {'enUS': 'Plain Bolt'},
           {'enUS': 'Deal $3 damage.', 'deDE': 'Verursacht $3 Schaden.'}),
    entity('T_ZERO', 2, [(48, 1), (202, 4), (1635, 0)], name={'enUS': 'Zero Golem'}),
    entity('T_CLIENT', 3, [(48, 2), (45, 3), (183, 1400), (197, 1), (202, 7), (330, 0)], [(217, 0), (218, 1)], {'enUS': 'New Axe'},
           {'enUS': 'New text.', 'deDE': 'Neuer Text.'}),
    entity('T_FALLBACK', 4, [(48, 1), (202, 4)], name={'enUS': 'Scholar'}, text={'enUS': 'Draw a card.', 'deDE': 'Ziehe eine Karte.'}),
    entity('T_MISSING', 5, [(48, 1), (202, 5)], name={'enUS': 'Hush'}, text={'enUS': 'Silence a minion.'}),
    entity('T_TOKEN', 6, [(48, 1), (202, 5)], name={'enUS': 'Spark'}, text={'enUS': 'Deal $2 damage.', 'deDE': 'Verursacht $3 Schaden.'}),
    entity('T_RETAIL', 7, [(48, 1), (202, 5)], name={'enUS': 'Shield'},
           text={'enUS': '[x]Gain 2_Armor.', 'deDE': 'Erhalte 2_Rüstung (neu).'}),
    entity('T_SNAP', 8, [(48, 1), (202, 4), (321, 0)], name={'enUS': 'Snap'}, text={'enUS': 'Taunt', 'deDE': 'Spott'}),
    entity('T_ORIG', 9, [(48, 2), (202, 4)], name={'enUS': 'Original'}, text={'enUS': 'Rush', 'deDE': 'Ansturm'}),
    entity('T_APP', 10, [(48, 1), (183, 1400), (202, 5), (330, 0)], [(217, 0), (218, 1)], {'enUS': 'Appended'},
           {'enUS': 'Deal $1 damage to_a minion.&', 'deDE': 'Verursacht $1 Schaden.'}),
    entity('T_APP2', 13, [(48, 4), (202, 4)], name={'enUS': 'Hand'}),
    entity('T_NEW', 11, [(202, 4), (48, 3)], [(218, 1), (217, 1)], {'enUS': 'Newcomer'},
           {'enUS': 'Battlecry: Draw a card.', 'deDE': 'Kampfschrei: Ziehe eine Karte.'}),
    entity('T_EMPTY', 12, [(48, 0), (202, 5), (321, 1)], name={'enUS': 'Blank'}),
    entity('CORE_T_ORIG', 109, [(202, 4), (48, 2), (321, 1)], name={'enUS': 'Original'}, text={'enUS': 'Rush', 'deDE': 'Ansturm'}),
    # Listed only by test_reprint_of_and_waves: a Wild copy of a base row and a later copy of an overlay (Core) row.
    entity('VAN_T_ORIG', 209, [(202, 4), (48, 2), (183, 1646), (321, 1)], name={'enUS': 'Original'}, text={'enUS': 'Rush'}),
    entity('T_LATER', 210, [(202, 4), (48, 2), (183, 1810), (321, 1)], name={'enUS': 'Original'}, text={'enUS': 'Rush'}),
]
PATCHES = {'base': {'T_CLIENT': {'tags': {'del': [197]}, 'refs': {'set': [[197, 1]]}}, 'T_APP2': {'tags': [[202, 4], [48, 4], [479, 1]]}},
           'overlay': {'T_NEW': {'textPad': ['', ' '], 'tags': {'set': [[330, 0]]}}}}
EXPORT_SHA = '0' * 64


def h(text):
    return gen.text_hash(text)


class SyntheticTests(unittest.TestCase):
    def setUp(self):
        self.temp = Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, self.temp)
        self.base_path, self.build_path = self.temp / 'base' / 'CardDefs.xml', self.temp / 'build' / 'CardDefs.xml'
        for path, entities in ((self.base_path, BASE), (self.build_path, BUILD)):
            path.parent.mkdir()
            path.write_bytes(card_defs(entities))
        self.build_sha = hashlib.sha256(self.build_path.read_bytes()).hexdigest()
        self.overrides = {
            'schemaVersion': 1, 'meta': TEST_META, '_comment': ['synthetic'],
            'sources': {'base': {'label': 'base 1', 'tag': '1', 'build': '1', 'sha256': hashlib.sha256(self.base_path.read_bytes()).hexdigest()},
                        'build': {'label': 'build 2', 'tag': '2', 'build': '9.0.0.2', 'sha256': self.build_sha}},
            'exportSha256': EXPORT_SHA, 'appended': ['T_APP', 'T_APP2'], 'snapshots': ['T_SNAP'], 'reprints': ['CORE_T_ORIG'],
            'retailText': ['T_RETAIL'], 'overlay': ['CORE_T_ORIG', 'T_EMPTY', 'T_NEW'], 'patches': PATCHES}
        self.overrides_path, self.drift_path = self.temp / 'overrides.json', self.temp / 'drift.json'
        self.overrides_path.write_bytes(gen.serialize_overrides(self.overrides))
        self.drift_path.write_text(json.dumps({'meta': TEST_META, 'exportSha256': EXPORT_SHA, 'clientRows': ['T_CLIENT']}), encoding='utf-8')
        self.out = self.temp / 'out'

    def args(self, *extra, out=None):
        return ['--meta', TEST_META, '--overrides', self.overrides_path, '--drift', self.drift_path, '--base-defs', self.base_path,
                '--build-defs', self.build_path, '--out', out or self.out, *extra]

    def generate(self, out=None):
        code, log = run(self.args(out=out))
        self.assertEqual(code, 0, log)
        return load((out or self.out) / f'{TEST_META}.json')

    def test_base_rows(self):
        cards = self.generate()['cards']
        self.assertEqual([r['id'] for r in cards], ['T_PLAIN', 'T_ZERO', 'T_CLIENT', 'T_FALLBACK', 'T_MISSING', 'T_TOKEN', 'T_RETAIL',
                                                    'T_SNAP', 'T_ORIG', 'T_APP', 'T_APP2'])
        rows = {r['id']: r for r in cards}
        # Base row: file order, the build's spell school inserted in tag order; a zero school is not inserted.
        self.assertEqual(gen.dump(rows['T_PLAIN']), gen.dump({'id': 'T_PLAIN', 'dbf': 1, 'name': 'Plain Bolt', 'text': 'Deal $3 damage.',
                         'textHash': h('Deal $3 damage.'), 'tags': [[48, 2], [183, 2], [202, 5], [1635, 2], [2000, 1]], 'refs': [[217, 1]]}))
        self.assertEqual(gen.dump(rows['T_ZERO']), gen.dump({'id': 'T_ZERO', 'dbf': 2, 'name': 'Zero Golem', 'tags': [[48, 1], [202, 4], [330, 0]]}))
        # Client row: build's nonzero tags, weapon 45 as 187, its own 183 kept, nonzero refs; then its patch (a tag the export has
        # as a referenced tag).
        self.assertEqual(gen.dump(rows['T_CLIENT']), gen.dump({'id': 'T_CLIENT', 'dbf': 3, 'name': 'New Axe', 'text': 'New text.',
                         'textHash': h('New text.'), 'tags': [[48, 2], [183, 3], [187, 3], [202, 7]], 'refs': [[197, 1], [218, 1]]}))
        # Appended: from the build, zero tags and refs dropped, layout marks resolved; the hand tag list replaces the tags.
        app_text = 'Deal $1 damage to' + NBSP + 'a minion.'
        self.assertEqual(gen.dump(rows['T_APP']), gen.dump({'id': 'T_APP', 'dbf': 10, 'name': 'Appended', 'text': app_text,
                         'textHash': h(app_text), 'tags': [[48, 1], [183, 1400], [202, 5]], 'refs': [[218, 1]]}))
        self.assertEqual(gen.dump(rows['T_APP2']), gen.dump({'id': 'T_APP2', 'dbf': 13, 'name': 'Hand', 'tags': [[202, 4], [48, 4], [479, 1]]}))

    def test_overlay_rows(self):
        facts = self.generate()
        overlay = facts['overlay']
        self.assertEqual({k: overlay[k] for k in ('schemaVersion', 'sourceBuild', 'exportSha256')},
                         {'schemaVersion': 1, 'sourceBuild': '9.0.0.2', 'exportSha256': EXPORT_SHA})
        rows = overlay['cards']
        self.assertEqual([r['id'] for r in rows], ['CORE_T_ORIG', 'T_EMPTY', 'T_NEW', 'T_SNAP'])
        want = [
            {'id': 'CORE_T_ORIG', 'dbf': 109, 'name': 'Original', 'text': 'Rush', 'textHash': h('Rush'), 'tags': [[48, 2], [202, 4], [321, 1]],
             'originalId': 'T_ORIG', 'originalDbf': 9},
            {'id': 'T_EMPTY', 'dbf': 12, 'name': 'Blank', 'text': '', 'textHash': h(''), 'tags': [[48, 0], [202, 5], [321, 1]]},
            {'id': 'T_NEW', 'dbf': 11, 'name': 'Newcomer', 'text': 'Battlecry: Draw a card. ', 'textHash': h('Battlecry: Draw a card. '),
             'tags': [[48, 3], [202, 4], [321, 0], [330, 0]], 'refs': [[217, 1], [218, 1]]},
            {'id': 'T_SNAP', 'dbf': 8, 'name': 'Snap', 'text': 'Taunt', 'textHash': h('Taunt'), 'tags': [[48, 1], [202, 4], [321, 0]], 'snapshot': True},
        ]
        self.assertEqual([gen.dump(r) for r in rows], [gen.dump(r) for r in want])

    def test_reprint_of_and_waves(self):
        """reprintOf names the original of a later-wave copy, a base row or an overlay row, and the rows keep their sorted place;
        waves only lists ids (each a card row, once). A chain, an unknown original or a wave id with no row is refused."""
        self.overrides.update(reprintOf={'T_LATER': 'CORE_T_ORIG', 'VAN_T_ORIG': 'T_ORIG'},
                              overlay=self.overrides['overlay'] + ['VAN_T_ORIG', 'T_LATER'],
                              waves=[{'wave': 1, 'approved': '2026-01-01', 'ids': ['T_LATER', 'VAN_T_ORIG']}])
        self.overrides_path.write_bytes(gen.serialize_overrides(self.overrides))
        self.assertEqual(load(self.overrides_path)['reprintOf'], self.overrides['reprintOf'])
        rows = {r['id']: r for r in self.generate()['overlay']['cards']}
        self.assertEqual([r for r in rows], ['CORE_T_ORIG', 'T_EMPTY', 'T_LATER', 'T_NEW', 'T_SNAP', 'VAN_T_ORIG'])
        self.assertEqual((rows['T_LATER']['originalId'], rows['T_LATER']['originalDbf']), ('CORE_T_ORIG', 109))
        self.assertEqual((rows['VAN_T_ORIG']['originalId'], rows['VAN_T_ORIG']['originalDbf']), ('T_ORIG', 9))
        self.assertEqual(list(rows['VAN_T_ORIG'])[-2:], ['originalId', 'originalDbf'])
        for change, message in (({'reprintOf': {'T_LATER': 'VAN_T_ORIG', 'VAN_T_ORIG': 'T_ORIG'}}, 'reprint'),
                                ({'reprintOf': {'T_LATER': 'T_NOPE'}}, 'no row'),
                                ({'reprintOf': {'CORE_T_ORIG': 'T_ORIG'}}, 'also in reprints'),
                                ({'waves': [{'wave': 1, 'ids': ['T_NOPE']}]}, 'not a card row'),
                                ({'waves': [{'wave': 1, 'ids': ['T_LATER']}, {'wave': 2, 'ids': ['T_LATER']}]}, 'two waves')):
            self.overrides_path.write_bytes(gen.serialize_overrides(dict(self.overrides, **change)))
            code, log = run(self.args(out=self.temp / 'refused'))
            self.assertEqual(code, 2, log)
            self.assertIn(message, log)

    def test_card_file_layout(self):
        self.generate()
        data = (self.out / f'{TEST_META}.json').read_bytes()
        lines = data.split(b'\n')
        self.assertEqual(lines[:2], [b'{"schemaVersion":1,"meta":"test-meta",', b'"cards":['])
        self.assertEqual(lines[-1], b'')
        self.assertEqual(lines[-2], b']}}')
        self.assertNotIn(b'\r', data)

    def test_locale_files(self):
        self.generate()
        de = load(self.out / f'{TEST_META}.deDE.json')
        self.assertEqual({k: de[k] for k in de if k != 'text'}, {
            'schemaVersion': 2, 'meta': TEST_META, 'locale': 'deDE', 'baseSourceBuild': '1', 'overlaySourceBuild': '9.0.0.2',
            'overlayLocaleSource': 'build 2', 'overlayLocaleSha256': self.build_sha,
            'excluded': ['T_CLIENT'], 'missing': ['T_MISSING'], 'tokenMismatch': ['T_TOKEN'], 'retailText': ['T_RETAIL']})
        k = gen.text_key
        self.assertEqual(list(de['text'].items()), [
            ('T_PLAIN', [k('Deal $3 damage.'), 'Verursacht $3 Schaden.']),                        # base translation
            ('T_FALLBACK', [k('Draw a card.'), 'Ziehe eine Karte.']),                             # base has English only: build's
            ('T_RETAIL', [k('Gain 2' + NBSP + 'Armor.'), 'Erhalte 2_Rüstung (neu).']),            # retail: build English, marks undone
            ('T_SNAP', [k('Taunt'), 'Spott']),                                                    # a snapshot's base row, not its overlay row
            ('T_ORIG', [k('Rush'), 'Ansturm']),
            ('T_APP', [k('Deal $1 damage to' + NBSP + 'a minion.'), 'Verursacht $1 Schaden.']),  # equal with the marks undone
            ('CORE_T_ORIG', [k('Rush'), 'Ansturm']),
            ('T_NEW', [k('Battlecry: Draw a card.'), 'Kampfschrei: Ziehe eine Karte.']),          # equal after trimming
        ])
        self.assertNotEqual(k('Gain 2' + NBSP + 'Armor.'), k('Gain 2 Armor.'))
        fr = load(self.out / f'{TEST_META}.frFR.json')
        self.assertEqual(fr['text'], {})
        self.assertEqual(fr['missing'], ['T_PLAIN', 'T_CLIENT', 'T_FALLBACK', 'T_MISSING', 'T_TOKEN', 'T_RETAIL', 'T_SNAP', 'T_ORIG',
                                         'T_APP', 'CORE_T_ORIG', 'T_NEW'])
        self.assertEqual(sorted(p.name for p in self.out.iterdir()),
                         sorted([f'{TEST_META}.json'] + [f'{TEST_META}.{loc}.json' for loc in gen.LOCALES]))

    def test_deterministic_and_check(self):
        self.generate()
        second = self.temp / 'second'
        self.generate(out=second)
        for path in sorted(self.out.iterdir()):
            self.assertEqual(path.read_bytes(), (second / path.name).read_bytes(), path.name)
        code, log = run(self.args('--check'))
        self.assertEqual((code, log.count('ok   ')), (0, 14), log)
        target = self.out / f'{TEST_META}.ruRU.json'
        target.write_bytes(target.read_bytes() + b'\n')
        code, log = run(self.args('--check'))
        self.assertEqual(code, 1, log)
        self.assertIn('STALE', log)

    def test_refuses_a_file_that_is_not_pinned(self):
        self.base_path.write_bytes(self.base_path.read_bytes() + b'\n')
        code, log = run(self.args('--check'))
        self.assertEqual(code, 2, log)
        self.assertIn('pins', log)

    def test_patches_are_needed_and_derive_back(self):
        """Without its patches a patched row comes out differently, and --derive-patches gives the same patches back."""
        facts = self.generate()
        overrides = dict(self.overrides, patches={'base': {}, 'overlay': {}})
        self.overrides_path.write_bytes(gen.serialize_overrides(overrides))
        bare = self.generate(out=self.temp / 'bare')
        for kind, rows, bare_rows in (('base', facts['cards'], bare['cards']), ('overlay', facts['overlay']['cards'], bare['overlay']['cards'])):
            for row, bare_row in zip(rows, bare_rows):
                self.assertEqual(row != bare_row, row['id'] in PATCHES[kind], row['id'])
        code, log = run(self.args('--derive-patches'))
        self.assertEqual(code, 0, log)
        self.assertEqual(load(self.overrides_path)['patches'], PATCHES)

    def test_client_export_check(self):
        """--client-export rebuilds overlay and client rows the way the private overlay generator does: the shipped rows written
        back in plugin/CardDbExport.cs's card shape give no problem, a changed tag does."""
        facts = self.generate()
        cards, overlay = facts['cards'], facts['overlay']['cards']

        def card(row):
            return {'id': row['id'], 'dbf': row['dbf'], 'name': {'enUS': row['name']}, 'text': {'enUS': row.get('text', '')},
                    'tags': [list(p) for p in row['tags']], 'refs': [list(p) for p in row.get('refs', [])]}
        export = {r['id']: card(r) for r in overlay}
        client = next(r for r in cards if r['id'] == 'T_CLIENT')
        export['T_CLIENT'] = card(client)
        self.assertEqual(gen.client_export_problems(export, cards, overlay, ['T_CLIENT']), [])
        export['T_NEW']['tags'].append([331, 0])
        export['T_CLIENT']['tags'][0][1] = 9
        self.assertEqual(gen.client_export_problems(export, cards, overlay, ['T_CLIENT']),
                         ['overlay row T_NEW: differs from the client export', 'client row T_CLIENT: differs from the client export'])
        export_path = self.temp / 'cards.json'
        export_path.write_text('{"cards":[]}', encoding='utf-8')
        code, log = run(self.args('--check', '--client-export', export_path))
        self.assertEqual(code, 2, log)
        self.assertIn('pins', log)


class HelperTests(unittest.TestCase):
    def test_text_key_matches_the_plugin(self):
        # installer/SoloStone.Launcher.Tests/LocalizedTextTests.cs pins the same values for LocalizedCardText.Key.
        self.assertEqual(gen.text_key(''), '811c9dc5')
        self.assertEqual(gen.text_key('a'), 'e40c292c')
        self.assertEqual(gen.text_key(' \ta\n '), gen.text_key('a'))
        self.assertEqual(gen.text_key('Deal $8 damage. @spelldmg'), gen.text_key('Deal $8 damage.'))

    def test_without_layout_matches_the_plugin(self):
        resolved = 'Whenever this minion takes damage, draw a' + NBSP + 'card.'
        self.assertEqual(gen.without_layout('[x]Whenever this minion\ntakes damage,& draw a_card.'), resolved)

    def test_patch_round_trip(self):
        row = gen.with_text({'id': 'X', 'dbf': 1, 'name': 'N', 'tags': [[48, 1], [202, 4]]}, 'T')
        want = gen.with_text({'id': 'X', 'dbf': 1, 'name': 'N ', 'tags': [[2, 0], [48, 1], [202, 4], [321, 0]],
                              'refs': [[217, 1]]}, ' T')
        patch = gen.derive_patch(row, want)
        self.assertEqual(patch, {'namePad': ['', ' '], 'textPad': [' ', ''], 'tags': {'set': [[2, 0], [321, 0]]}, 'refs': {'set': [[217, 1]]}})
        self.assertEqual(gen.apply_patch(row, patch), want)
        reordered = dict(row, tags=[[202, 4], [48, 1]])
        self.assertEqual(gen.derive_patch(row, reordered), {'tags': [[202, 4], [48, 1]]})

    def test_reads_card_defs(self):
        xml = ('<?xml version="1.0" encoding="utf-8"?>\n<CardDefs build="1">\n<Entity CardID="T_1" ID="7" version="2">'
               '<Tag enumID="185" name="CARDNAME" type="LocString"><enUS>Made Up</enUS><deDE>Erfunden</deDE></Tag>'
               '<Tag enumID="351" name="FLAVORTEXT" type="LocString"><enUS>dropped</enUS></Tag>'
               '<Tag enumID="342" name="ARTISTNAME" type="String">dropped</Tag>'
               '<Tag enumID="48" name="COST" type="Int" value="3"/><Tag cardID="T_2" enumID="380" name="HERO_POWER" type="Card" value="8"/>'
               '<ReferencedTag enumID="217" name="DEATHRATTLE" type="Int" value="1"/></Entity>\n</CardDefs>\n')
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / 'CardDefs.xml'
            path.write_text(xml, encoding='utf-8')
            self.assertEqual(gen.read_card_defs(path), [{'id': 'T_1', 'dbf': 7, 'tags': [[48, 3], [380, 8]], 'refs': [[217, 1]],
                                                         'name': {'enUS': 'Made Up', 'deDE': 'Erfunden'}}])

    def test_overrides_file_is_written_as_the_generator_writes_it(self):
        self.assertEqual(gen.serialize_overrides(load(OVERRIDES)), OVERRIDES.read_bytes())

    def test_overrides_hold_no_card_text(self):
        overrides = load(OVERRIDES)
        for kind in ('base', 'overlay'):
            for card_id, patch in overrides['patches'][kind].items():
                self.assertFalse({'name', 'text'} & set(patch), card_id)
                for key in ('textPad', 'namePad'):
                    self.assertTrue(key not in patch or not ''.join(patch[key]).strip(), card_id)


# ----------------------------------------------------------------------------------------------------------- full inputs

# A plain base row, the spell-school insertion, client rows with and without a patch, appended rows (layout rule and hand
# patch), overlay rows with zero-valued tags, padding and card-set patches, a snapshot, a reprint, an empty text, retail
# text, a missing translation and placeholder mismatches.
SUBSET_IDS = {'ART_BOT_Bundle_001', 'AT_001', 'AT_002', 'AT_005', 'AT_042a', 'AT_051', 'AT_055', 'BE_004', 'BE_008e', 'BE_009e2',
              'BT_416e', 'CATA_725', 'CORE_AT_055', 'CORE_CS2_189', 'CORE_EX1_011', 'CS1h_001', 'CS2_009e', 'CS2_102', 'DALA_BOSS_45h',
              'DREAM_01', 'EDR_525B', 'EX1_165', 'HERO_01bp', 'REV_990e', 'TB_BaconUps_101e'}
SKIP = ('the hsdata CardDefs.xml files are not here: run tools/gen_card_facts.py --fetch data/hsdata (or set SOLOSTONE_HSDATA '
        'to a folder holding 38377/CardDefs.xml and 254477/CardDefs.xml) to run the checks against the full inputs')


def full_inputs():
    folder = Path(os.environ.get('SOLOSTONE_HSDATA') or ROOT / 'data' / 'hsdata')
    overrides = load(OVERRIDES)
    paths = [folder / overrides['sources'][role]['tag'] / 'CardDefs.xml' for role in ('base', 'build')]
    return paths if all(p.is_file() for p in paths) else None


class SubsetTests(unittest.TestCase):
    """The rows and locale entries of SUBSET_IDS, from both exports cut down to those ids, equal the committed files."""

    @classmethod
    def setUpClass(cls):
        paths = full_inputs()
        if paths is None:
            raise unittest.SkipTest(SKIP)
        cls.overrides, cls.drift = load(OVERRIDES), load(DRIFT)
        cls.base = [e for e in gen.load_defs(paths[0], cls.overrides['sources']['base']['sha256'], 'base')[0] if e['id'] in SUBSET_IDS]
        cls.build = [e for e in gen.load_defs(paths[1], cls.overrides['sources']['build']['sha256'], 'build')[0] if e['id'] in SUBSET_IDS]
        cls.cards, cls.overlay = gen.build_rows(cls.base, cls.build, cls.overrides, cls.drift['clientRows'], subset=True)
        cls.shipped = load(FACTS / (META + '.json'))

    def shipped_rows(self, rows):
        return [row for row in rows if row['id'] in SUBSET_IDS]

    def test_subset_is_the_ids_of_both_exports(self):
        self.assertEqual({e['id'] for e in self.base} | {e['id'] for e in self.build}, SUBSET_IDS)

    def test_base_rows_byte_for_byte(self):
        want = self.shipped_rows(self.shipped['cards'])
        self.assertEqual([gen.dump(r) for r in self.cards], [gen.dump(r) for r in want])
        kinds = {r['id'] for r in want}
        for needed in ('AT_001', 'AT_005', 'AT_042a', 'CORE_EX1_011', 'CORE_CS2_189', 'HERO_01bp'):
            self.assertIn(needed, kinds, 'subset covers ' + needed)

    def test_overlay_rows_byte_for_byte(self):
        want = self.shipped_rows(self.shipped['overlay']['cards'])
        self.assertEqual([gen.dump(r) for r in self.overlay], [gen.dump(r) for r in want])
        self.assertTrue(any(r.get('snapshot') for r in self.overlay) and any('originalId' in r for r in self.overlay))

    def test_patches_are_needed(self):
        """Without its patches a patched subset row comes out differently: the patches carry real data."""
        cards, overlay = gen.build_rows(self.base, self.build, self.overrides, self.drift['clientRows'], patches=False, subset=True)
        produced = {r['id']: r for r in cards + overlay}
        patched = (set(self.overrides['patches']['base']) | set(self.overrides['patches']['overlay'])) & SUBSET_IDS
        self.assertTrue(patched)
        for row in self.cards + self.overlay:
            if row['id'] in patched:
                self.assertNotEqual(produced[row['id']], row, row['id'])

    def test_locale_entries(self):
        sha = self.overrides['sources']['build']['sha256']
        files = gen.build_locales(self.cards, self.overlay, self.base, self.build, self.overrides, sha)
        self.assertEqual(sorted(files), sorted(gen.LOCALES))
        seen = {'missing': 0, 'tokenMismatch': 0, 'retail': 0}
        for locale, (head, entries) in files.items():
            shipped = load(FACTS / f'{META}.{locale}.json')
            for key in ('schemaVersion', 'meta', 'locale', 'baseSourceBuild', 'overlaySourceBuild', 'overlayLocaleSource',
                        'overlayLocaleSha256', 'retailText'):
                self.assertEqual(head[key], shipped[key], f'{locale} {key}')
            for key in ('excluded', 'missing', 'tokenMismatch'):
                self.assertEqual(head[key], [i for i in shipped[key] if i in SUBSET_IDS], f'{locale} {key}')
            seen['missing'] += len(head['missing'])
            seen['tokenMismatch'] += len(head['tokenMismatch'])
            want = [(i, e) for i, e in shipped['text'].items() if i in SUBSET_IDS]
            self.assertEqual([gen.dump(p) for p in entries], [gen.dump(list(p)) for p in want], locale)
            seen['retail'] += sum(1 for i, _ in entries if i in head['retailText'])
        self.assertTrue(all(seen.values()), f'the subset exercises each locale rule: {seen}')


class FullCheckTests(unittest.TestCase):
    def test_committed_files_match_the_pinned_exports(self):
        paths = full_inputs()
        if paths is None:
            self.skipTest(SKIP)
        code, log = run(['--base-defs', paths[0], '--build-defs', paths[1], '--check'])
        self.assertEqual(code, 0, log)
        self.assertEqual(log.count('ok   '), 14, log)
        with tempfile.TemporaryDirectory() as temp:
            for path in FACTS.glob(META + '*.json'):
                shutil.copy(path, temp)
            target = Path(temp) / f'{META}.json'
            data = target.read_bytes()
            target.write_bytes(data.replace(b'"meta":"violet-hold-2026-09",\n"cards"', b'"meta":"violet-hold-2026-09",\n "cards"'))
            code, log = run(['--base-defs', paths[0], '--build-defs', paths[1], '--check', '--out', temp])
            self.assertEqual(code, 1, log)
            self.assertIn('STALE', log)
            # --derive-patches on an unchanged card file reproduces the committed overrides byte for byte.
            copy = Path(temp) / 'overrides.json'
            shutil.copy(OVERRIDES, copy)
            target.write_bytes(data)
            code, log = run(['--base-defs', paths[0], '--build-defs', paths[1], '--out', temp, '--overrides', copy, '--derive-patches'])
            self.assertEqual(code, 0, log)
            self.assertEqual(copy.read_bytes(), OVERRIDES.read_bytes())


if __name__ == '__main__':
    unittest.main()

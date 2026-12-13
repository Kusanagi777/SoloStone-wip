#!/usr/bin/env python3
"""Generate the per-meta card file and its 13 locale files (facts/README.md) from card definition exports.

    gen_card_facts.py --base-defs B.xml --build-defs X.xml            write facts/<meta>.json and facts/<meta>.<locale>.json
    gen_card_facts.py --base-defs B.xml --build-defs X.xml --check    compare instead of writing; exit 1 on any difference
    gen_card_facts.py --base-defs B.xml --build-defs X.xml --out DIR  write into DIR instead of facts/
    gen_card_facts.py --fetch DIR                                     download both inputs into DIR (the only network step)
    gen_card_facts.py ... --client-export cards.json.gz --check       also check the overlay against the private client export

Python 3 standard library only. Generation is offline and deterministic: the same inputs give the same bytes.

Inputs (each refused unless its SHA-256 is the one the overrides file pins):
  --base-defs   HearthSim hsdata CardDefs.xml at tag 38377: the base rows (`cards`), in file order, and their translations.
  --build-defs  HearthSim hsdata CardDefs.xml at tag 254477 (client 37.0.0.254477): the overlay rows, the client rows and the
                spell school of the base rows, the 30 appended base rows, and every other translation. Its SHA-256 is the
                locale files' overlayLocaleSha256.
  --overrides   facts/generator/<meta>.json (the default; --meta picks another): what no public export holds. The id lists
                (appended base rows, overlay rows, snapshots, reprints and reprintOf, the engine's retail-text ids, the ids each
                addition wave gave the file) and `patches`, the
                frozen per-row difference between the rules below and the shipped rows. Most of it is where the private client export (cards.json.gz, whose
                SHA-256 is the overlay's exportSha256) encodes a card differently from hsdata: explicit zero-valued tags,
                trailing spaces, a few tag values and referenced tags. The rest is hand data (the appended rows were
                carried into the base build by hand).
  --drift       facts/drift/<meta>.json: its clientRows are rebuilt from the build export.
  --client-export  optional, private: the client export (plugin/CardDbExport.cs) the overlay was made from, refused unless its
                SHA-256 is exportSha256. With --check, every overlay row (all its tags, zeros kept, sorted) and every client row
                is also rebuilt from it and must equal the shipped row: the proof that the export-side patches are the export's.
                Not exercised on the real file here (it is the owner's); the test suite runs it on a synthetic export.

Rules (the patches then apply on top, field by field):
  base row     the base entity: id, dbf, name (185 enUS), text (184 enUS, absent without the tag), every Int/Card tag in file
               order, referenced tags in order. Without tag 1635 it gets the build entity's 1635, inserted in tag order.
  appended     the same from the build entity, without zero-valued tags, after every base entity, its text with the layout
               marks resolved ('_' as U+00A0, '&' dropped), as the maintainer carried these cards into the base build.
  client row   rebuilt from the build entity: its nonzero tags minus 183, a weapon's 45 as 187 when it has no 187, plus the
               row's own 183, sorted; name and text when not empty; nonzero referenced tags, sorted. dbf and 202 must agree.
  overlay row  the build entity: id, dbf, name, text ("" without the tag), every tag sorted, with [321,0] on a card that is not
               collectible (the client export lists it), referenced tags sorted. Sorted by id (ordinal). A reprint gets
               originalId (its id without "CORE_") and originalDbf (that base row's dbf); a `reprintOf` id gets the original
               the overrides name (a base row or another overlay row) and its dbf; a snapshot row gets "snapshot":true.
  locale entry for each row with English text, in card order (base rows that are not overlay ids, then overlay rows that are
               not snapshots): the translation of the base export (base rows) or of the build export (overlay rows, base rows
               the base export has only in English, retail-text ids), kept only when that export's English equals the card's
               after trimming or with the layout marks undone. key = FNV-1a 32 of the trimmed English (for a retail-text id:
               of the build English with the layout marks undone, which is what the engine plays). No translation:
               `missing`; different English: `excluded`; other $N/#N numbers than the English: `tokenMismatch`.

Exit code: 0 written or up to date, 1 --check found a difference, 2 bad input (wrong hash, missing file, inconsistent data).
"""
import argparse
import gzip
import hashlib
import json
import os
from pathlib import Path
import re
import sys
import urllib.request
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
META = 'violet-hold-2026-09'
LOCALES = ('deDE', 'esES', 'esMX', 'frFR', 'itIT', 'jaJP', 'koKR', 'plPL', 'ptBR', 'ruRU', 'thTH', 'zhCN', 'zhTW')
NAME, TEXT, CARD_SET, HEALTH, COLLECTIBLE, DURABILITY, CARDTYPE, SPELL_SCHOOL = 185, 184, 183, 45, 321, 187, 202, 1635
WEAPON = 7
ROW_KEYS = ('id', 'dbf', 'name', 'text', 'textHash', 'tags', 'refs', 'reqs', 'entourage', 'originalId', 'originalDbf', 'snapshot')
FETCH_URL = 'https://raw.githubusercontent.com/HearthSim/hsdata/{tag}/CardDefs.xml'


class InputError(Exception):
    pass


# ---------------------------------------------------------------------------------------------------------------- inputs

def sha256_file(path):
    digest = hashlib.sha256()
    with open(path, 'rb') as stream:
        for block in iter(lambda: stream.read(1 << 20), b''):
            digest.update(block)
    return digest.hexdigest()


def read_card_defs(path):
    """The entities of a CardDefs.xml in file order, normalized:
    {'id', 'dbf', 'tags': [[n, v]...] (Int and Card tags, file order), 'refs': [[n, v]...], 'name': {locale: s}, 'text': {locale: s}}.
    'name'/'text' are absent when the entity has no such tag. Other string tags are dropped."""
    entities = []
    for _, element in ET.iterparse(str(path), events=('end',)):
        if element.tag != 'Entity':
            continue
        entity = {'id': element.get('CardID'), 'dbf': int(element.get('ID')), 'tags': [], 'refs': []}
        for child in element:
            if child.tag == 'Tag':
                number, kind = int(child.get('enumID')), child.get('type')
                if kind == 'LocString':
                    if number in (NAME, TEXT):
                        entity['name' if number == NAME else 'text'] = {loc.tag: loc.text or '' for loc in child}
                elif kind in ('Int', 'Card', 'Bool'):
                    entity['tags'].append([number, int(child.get('value'))])
                elif kind != 'String':
                    raise InputError(f'{path}: {entity["id"]}: unknown tag type {kind!r}')
            elif child.tag == 'ReferencedTag':
                entity['refs'].append([int(child.get('enumID')), int(child.get('value'))])
            else:
                raise InputError(f'{path}: {entity["id"]}: unknown element <{child.tag}> (the card file has no reqs or entourage)')
        entities.append(entity)
        element.clear()
    return entities


def load_defs(path, pinned, what):
    """A CardDefs.xml whose SHA-256 is pinned, or a normalized entity subset (JSON, tests) that names the same pin."""
    path = Path(path)
    if not path.is_file():
        raise InputError(f'{what}: no file {path} (gen_card_facts.py --fetch DIR downloads it)')
    if path.suffix == '.json':
        subset = json.loads(path.read_text(encoding='utf-8'))
        if subset.get('subsetOf') != pinned:
            raise InputError(f'{what}: {path} is a subset of {subset.get("subsetOf")}, not of the pinned {pinned}')
        return subset['entities'], pinned, True
    digest = sha256_file(path)
    if digest != pinned:
        raise InputError(f'{what}: {path} has SHA-256 {digest}; the overrides file pins {pinned}')
    return read_card_defs(path), digest, False


def read_json(path, what):
    try:
        return json.loads(Path(path).read_text(encoding='utf-8'))
    except FileNotFoundError:
        raise InputError(f'{what}: no file {path}')


# ------------------------------------------------------------------------------------------------------------------ rules

def text_hash(text):
    return hashlib.sha256(text.encode('utf-8')).hexdigest()[:16]


def english(entity, field):
    values = entity.get(field)
    return None if values is None else values.get('enUS', '')


def tag_map(tags):
    return {number: value for number, value in tags}


def insert_sorted(pairs, pair):
    """Put [n, v] before the first pair with a larger number (in place)."""
    at = next((i for i, (number, _) in enumerate(pairs) if number > pair[0]), len(pairs))
    pairs.insert(at, list(pair))


def make_row(**fields):
    row = {}
    for key in ROW_KEYS:
        if fields.get(key) is not None:
            row[key] = fields[key]
    unknown = set(fields) - set(ROW_KEYS)
    if unknown:
        raise InputError(f'unknown row fields {sorted(unknown)}')
    return row


def with_text(row, text):
    row.pop('text', None)
    row.pop('textHash', None)
    if text is not None:
        row['text'] = text
        row['textHash'] = text_hash(text)
    return order_row(row)


def order_row(row):
    return {key: row[key] for key in ROW_KEYS if key in row}


def base_row(entity, build):
    tags = [list(pair) for pair in entity['tags']]
    if build is not None and SPELL_SCHOOL not in tag_map(tags):
        school = tag_map(build['tags']).get(SPELL_SCHOOL)
        if school:
            insert_sorted(tags, [SPELL_SCHOOL, school])
    row = make_row(id=entity['id'], dbf=entity['dbf'], name=english(entity, 'name'), tags=tags,
                   refs=[list(pair) for pair in entity['refs']] or None)
    return with_text(row, english(entity, 'text'))


def appended_row(build):
    row = make_row(id=build['id'], dbf=build['dbf'], name=english(build, 'name'),
                   tags=[list(pair) for pair in build['tags'] if pair[1]], refs=[list(pair) for pair in build['refs'] if pair[1]] or None)
    text = english(build, 'text')
    return with_text(row, None if text is None else text.replace('_', '\u00a0').replace('&', ''))


def client_row(old, build):
    """A drift-file client row rebuilt from the build export; keeps its own 183 (and reqs/entourage, never present today)."""
    if build is None:
        raise InputError(f'client row {old["id"]}: the build export has no such card')
    old_tags, new_tags = tag_map(old['tags']), tag_map(build['tags'])
    if build['dbf'] != old['dbf'] or new_tags.get(CARDTYPE) != old_tags.get(CARDTYPE):
        raise InputError(f'client row {old["id"]}: dbf or card type differs from the build export')
    tags = {number: value for number, value in new_tags.items() if value and number != CARD_SET}
    if tags.get(CARDTYPE) == WEAPON and HEALTH in tags and DURABILITY not in tags:
        tags[DURABILITY] = tags.pop(HEALTH)
    if CARD_SET in old_tags:
        tags[CARD_SET] = old_tags[CARD_SET]
    name, text = english(build, 'name'), english(build, 'text')
    row = dict(old)
    row['tags'] = [[number, tags[number]] for number in sorted(tags)]
    refs = sorted(([number, value] for number, value in tag_map(build['refs']).items() if value))
    row.pop('refs', None)
    if refs:
        row['refs'] = refs
    if name:
        row['name'] = name
    return with_text(order_row(row), text) if text else order_row(row)


def overlay_row(build, reprint_of=None, snapshot=False):
    tags = tag_map(build['tags'])
    if not tags.get(COLLECTIBLE):
        tags.setdefault(COLLECTIBLE, 0)
    refs = tag_map(build['refs'])
    row = make_row(id=build['id'], dbf=build['dbf'], name=english(build, 'name') or '', tags=[[n, tags[n]] for n in sorted(tags)],
                   refs=[[n, refs[n]] for n in sorted(refs)] or None,
                   originalId=reprint_of['id'] if reprint_of else None, originalDbf=reprint_of['dbf'] if reprint_of else None,
                   snapshot=True if snapshot else None)
    return with_text(row, english(build, 'text') or '')


# ---------------------------------------------------------------------------------------------------------------- patches

def apply_pairs(pairs, patch):
    """`patch` is a full list (exact order) or {"set": [[n, v]...], "del": [n...]}: set replaces in place or inserts in tag order."""
    if isinstance(patch, list):
        return [list(pair) for pair in patch]
    pairs = [list(pair) for pair in pairs]
    drop = set(patch.get('del', ()))
    pairs = [pair for pair in pairs if pair[0] not in drop]
    for number, value in patch.get('set', ()):
        for pair in pairs:
            if pair[0] == number:
                pair[1] = value
                break
        else:
            insert_sorted(pairs, [number, value])
    return pairs


def apply_patch(row, patch):
    row = dict(row)
    for key, value in patch.items():
        if key == 'tags':
            row['tags'] = apply_pairs(row['tags'], value)
        elif key == 'refs':
            refs = apply_pairs(row.get('refs', []), value)
            row.pop('refs', None)
            if refs:
                row['refs'] = refs
        elif key == 'text':
            row = with_text(row, value)
        elif key in ('textPad', 'namePad'):
            field = key[:-3]
            padded = value[0] + row[field] + value[1]
            row = with_text(row, padded) if field == 'text' else dict(row, name=padded)
        elif key in ('name', 'dbf'):
            if value is None:
                row.pop(key, None)
            else:
                row[key] = value
        elif key != 'why':
            raise InputError(f'{row["id"]}: unknown patch field {key!r}')
    return order_row(row)


def pair_patch(generated, wanted):
    """The smallest patch turning `generated` pairs into `wanted`, or the full list when set/del cannot keep the order."""
    have, want = tag_map(generated), tag_map(wanted)
    patch = {}
    changed = [[n, v] for n, v in wanted if have.get(n) != v]
    removed = [n for n, _ in generated if n not in want]
    if changed:
        patch['set'] = changed
    if removed:
        patch['del'] = removed
    if apply_pairs(generated, patch) != [list(p) for p in wanted]:
        return [list(p) for p in wanted]
    return patch


def derive_patch(generated, wanted):
    patch = {}
    if generated.get('dbf') != wanted.get('dbf'):
        patch['dbf'] = wanted.get('dbf')
    for key in ('name', 'text'):
        have, want = generated.get(key), wanted.get(key)
        if have == want:
            continue
        at = want.find(have) if have and want else -1
        if at >= 0 and not want[:at].strip() and not want[at + len(have):].strip():
            patch[key + 'Pad'] = [want[:at], want[at + len(have):]]
        else:
            patch[key] = want
    if generated['tags'] != wanted['tags']:
        patch['tags'] = pair_patch(generated['tags'], wanted['tags'])
    if generated.get('refs', []) != wanted.get('refs', []):
        patch['refs'] = pair_patch(generated.get('refs', []), wanted.get('refs', []))
    if apply_patch(generated, patch) != wanted:
        raise InputError(f'{wanted["id"]}: cannot express the row as a patch')
    return patch


# ----------------------------------------------------------------------------------------------------------------- build

def build_rows(base_entities, build_entities, overrides, client_rows, patches=True, subset=False):
    """(cards, overlay rows) from the two exports, the overrides' id lists and (when `patches`) its patches.
    With `subset` (the full exports restricted to some ids, as the facts-generator suite does), an id of the overrides' lists that the
    inputs do not hold is skipped instead of refused, and so is a reprint whose original is not there."""
    build = {entity['id']: entity for entity in build_entities}
    base_patches = overrides['patches']['base'] if patches else {}
    overlay_patches = overrides['patches']['overlay'] if patches else {}
    client = set(client_rows)

    def need(card_id, what):
        entity = build.get(card_id)
        if entity is None and not subset:
            raise InputError(f'{what} {card_id}: the build export has no such card')
        return entity

    cards = []
    for entity in base_entities:
        row = base_row(entity, build.get(entity['id']))
        if entity['id'] in client:
            row = client_row(row, need(entity['id'], 'client row'))
        cards.append(row)
    for card_id in overrides['appended']:
        entity = need(card_id, 'appended row')
        if entity is None:
            continue
        row = appended_row(entity)
        if card_id in client:
            row = client_row(row, entity)
        cards.append(row)
    seen = set()
    for row in cards:
        if row['id'] in seen:
            raise InputError(f'base row {row["id"]} twice')
        seen.add(row['id'])
    cards = [apply_patch(row, base_patches[row['id']]) if row['id'] in base_patches else row for row in cards]
    by_id = {row['id']: row for row in cards}

    reprints, snapshots = set(overrides['reprints']), set(overrides['snapshots'])
    overlay = []
    for card_id in sorted(set(overrides['overlay']) | snapshots, key=lambda s: s.encode('utf-8')):
        entity = need(card_id, 'overlay row')
        if entity is None:
            continue
        original = None
        if card_id in reprints:
            if not card_id.startswith('CORE_') or card_id[5:] not in by_id:
                if subset:
                    continue
                raise InputError(f'reprint {card_id}: no base row {card_id[5:]}')
            original = by_id[card_id[5:]]
        if (card_id in by_id) != (card_id in snapshots):
            raise InputError(f'overlay row {card_id}: a base id must be a snapshot and a snapshot a base id')
        row = overlay_row(entity, original, card_id in snapshots)
        if card_id in overlay_patches:
            row = apply_patch(row, overlay_patches[card_id])
        overlay.append(row)
    overlay = link_reprints(cards, overlay, overrides, subset)
    check_waves(cards, overlay, overrides, subset)
    return cards, overlay


def link_reprints(cards, overlay, overrides, subset):
    """`reprintOf` {overlay id: original id}: originalId and originalDbf from the original's row, a base row or a non-snapshot
    overlay row (a card added in a later wave reprints a Core card that is itself an overlay row). Not a chain: the original is
    neither a reprint itself through reprintOf nor the card; and never an id of `reprints` (those take their 'CORE_' rule)."""
    reprint_of = overrides.get('reprintOf', {})
    if not reprint_of:
        return overlay
    rows = {row['id']: row for row in cards}
    rows.update({row['id']: row for row in overlay if not row.get('snapshot')})
    overlay_ids = {row['id'] for row in overlay if not row.get('snapshot')}
    if set(reprint_of) & set(overrides['reprints']):
        raise InputError(f'reprintOf {sorted(set(reprint_of) & set(overrides["reprints"]))[0]}: also in reprints')
    linked = []
    for row in overlay:
        original_id = reprint_of.get(row['id'])
        if original_id is None:
            linked.append(row)
            continue
        if original_id == row['id'] or original_id in reprint_of or row.get('snapshot'):
            raise InputError(f'reprintOf {row["id"]}: {original_id} is the card, a reprint or a snapshot')
        original = rows.get(original_id)
        if original is None:
            if subset:
                linked.append(row)
                continue
            raise InputError(f'reprintOf {row["id"]}: no row {original_id}')
        linked.append(order_row(dict(row, originalId=original_id, originalDbf=original['dbf'])))
    if not subset and set(reprint_of) - overlay_ids:
        raise InputError(f'reprintOf {sorted(set(reprint_of) - overlay_ids)[0]}: not an overlay id')
    return linked


def check_waves(cards, overlay, overrides, subset):
    """`waves`: the ids each owner-approved addition wave gave the shipped file (facts/README.md), for the engine and its proofs.
    Each id is a card row (an overlay id or, for a card that already had a base row, that row), in one wave only."""
    known = {row['id'] for row in cards} | {row['id'] for row in overlay if not row.get('snapshot')}
    seen = set()
    for wave in overrides.get('waves', []):
        for card_id in wave['ids']:
            if card_id in seen:
                raise InputError(f'wave {wave["wave"]}: {card_id} twice or in two waves')
            seen.add(card_id)
            if card_id not in known and not subset:
                raise InputError(f'wave {wave["wave"]}: {card_id} is not a card row')


# --------------------------------------------------------------------------------------------------------------- locales

def text_key(english_text):
    """FNV-1a 32 over the UTF-8 of the trimmed English, 8 lowercase hex digits (plugin/LocalizedCardText.cs Key)."""
    value = 0x811c9dc5
    for byte in canonical(english_text).encode('utf-8'):
        value = ((value ^ byte) * 0x01000193) & 0xffffffff
    return '%08x' % value


def canonical(english_text):
    suffix = ' @spelldmg'
    if english_text.endswith(suffix):
        english_text = english_text[:-len(suffix)]
    return english_text.strip(' \t\r\n')


def without_layout(english_text):
    """The English with the client's layout marks undone (plugin/LocalizedCardText.cs WithoutLayout)."""
    text = canonical(english_text)
    if text.startswith('[x]'):
        text = text[3:]
    text = text.replace('_', '\u00a0').replace('&', '').replace('\n', ' ')
    while '  ' in text:
        text = text.replace('  ', ' ')
    return text.strip(' \t\r\n')


TOKEN = re.compile(r'[$#]\d+')


def tokens(text):
    return sorted(TOKEN.findall(text))


def locale_order(cards, overlay):
    """(row, kind) in card order: base rows that are not non-snapshot overlay ids, then the non-snapshot overlay rows."""
    added = {row['id'] for row in overlay if not row.get('snapshot')}
    return [(row, 'base') for row in cards if row['id'] not in added] + [(row, 'overlay') for row in overlay if not row.get('snapshot')]


def build_locales(cards, overlay, base_entities, build_entities, overrides, build_sha):
    base = {entity['id']: entity for entity in base_entities}
    build = {entity['id']: entity for entity in build_entities}
    retail = set(overrides['retailText'])
    order = [(row, kind) for row, kind in locale_order(cards, overlay) if row.get('text')]
    files = {}
    for locale in LOCALES:
        entries, excluded, missing, mismatch = [], [], [], []
        for row, kind in order:
            card_id, card_english = row['id'], row['text']
            if card_id in retail:
                source = build.get(card_id)
                if source is None or 'text' not in source:
                    raise InputError(f'retail-text id {card_id}: the build export has no text')
                source_english = english(source, 'text')
                key = text_key(without_layout(source_english))
            else:
                source = None
                if kind == 'base':
                    candidate = base.get(card_id)
                    if candidate is not None and candidate.get('text', {}).get(locale):
                        source = candidate
                if source is None:
                    source = build.get(card_id)
                if source is None or not source.get('text', {}).get(locale):
                    missing.append(card_id)
                    continue
                source_english = english(source, 'text')
                if source_english.strip() != card_english.strip() and without_layout(source_english) != without_layout(card_english):
                    excluded.append(card_id)
                    continue
                key = text_key(card_english)
            translated = source.get('text', {}).get(locale)
            if not translated:
                missing.append(card_id)
                continue
            if tokens(translated) != tokens(source_english):
                mismatch.append(card_id)
                continue
            entries.append((card_id, [key, translated]))
        head = {'schemaVersion': 2, 'meta': overrides['meta'], 'locale': locale, 'baseSourceBuild': overrides['sources']['base']['build'],
                'overlaySourceBuild': overrides['sources']['build']['build'], 'overlayLocaleSource': overrides['sources']['build']['label'],
                'overlayLocaleSha256': build_sha, 'excluded': excluded, 'missing': missing, 'tokenMismatch': mismatch,
                'retailText': sorted(retail)}
        files[locale] = (head, entries)
    return files


# ---------------------------------------------------------------------------------------------------------- serialization

def dump(value):
    return json.dumps(value, ensure_ascii=False, separators=(',', ':'))


def serialize_facts(meta, cards, overlay, source_build, export_sha):
    out = ('{"schemaVersion":1,"meta":%s,\n"cards":[\n' % dump(meta) + ',\n'.join(dump(row) for row in cards) + '\n],\n'
           + '"overlay":{"schemaVersion":1,"sourceBuild":%s,"exportSha256":%s,"cards":[\n' % (dump(source_build), dump(export_sha))
           + ',\n'.join(dump(row) for row in overlay) + '\n]}}\n')
    return out.encode('utf-8')


def serialize_locale(head, entries):
    out = dump(head)[:-1] + ',"text":{\n' + ',\n'.join(dump(card_id) + ':' + dump(entry) for card_id, entry in entries) + '\n}}\n'
    return out.encode('utf-8')


def derive_patches(base_entities, build_entities, overrides, client_rows, shipped):
    """The patches that turn the rules' rows into the shipped card file's rows (maintenance: --derive-patches)."""
    cards, overlay = build_rows(base_entities, build_entities, overrides, client_rows, patches=False)
    patches = {'base': {}, 'overlay': {}}
    for kind, generated, wanted in (('base', cards, shipped['cards']), ('overlay', overlay, shipped['overlay']['cards'])):
        if [row['id'] for row in generated] != [row['id'] for row in wanted]:
            raise InputError(f'{kind}: the id lists of the overrides file do not give the shipped rows in order')
        for have, want in zip(generated, wanted):
            if have != want:
                patches[kind][want['id']] = derive_patch(have, want)
    return patches


def serialize_overrides(overrides):
    """The overrides file: one list or one patch per line, so a review diff shows each change on its own line."""
    lines = ['{']
    keys = [key for key in overrides if key != 'patches']
    for key in keys:
        value = overrides[key]
        if isinstance(value, list) and value and all(isinstance(item, str) for item in value) and key != '_comment':
            body = ',\n'.join(','.join(dump(item) for item in value[at:at + 12]) for at in range(0, len(value), 12))
            lines.append(f'{dump(key)}:[\n{body}\n],')
        elif key == '_comment':
            lines.append(f'{dump(key)}:[\n' + ',\n'.join(dump(item) for item in value) + '\n],')
        elif key == 'reprintOf':
            lines.append(f'{dump(key)}:{{\n' + ',\n'.join(f'{dump(k)}:{dump(v)}' for k, v in value.items()) + '\n},')
        elif key == 'waves':
            blocks = []
            for wave in value:
                head = dump({k: v for k, v in wave.items() if k != 'ids'})[:-1]
                ids = wave['ids']
                body = ',\n'.join(','.join(dump(item) for item in ids[at:at + 12]) for at in range(0, len(ids), 12))
                blocks.append(f'{head},"ids":[\n{body}\n]}}')
            lines.append(f'{dump(key)}:[\n' + ',\n'.join(blocks) + '\n],')
        else:
            lines.append(f'{dump(key)}:{dump(value)},')
    sections = []
    for kind in ('base', 'overlay'):
        rows = overrides['patches'][kind]
        sections.append(f'{dump(kind)}:{{\n' + ',\n'.join(f'{dump(card_id)}:{dump(rows[card_id])}' for card_id in rows) + '\n}')
    lines.append('"patches":{\n' + ',\n'.join(sections) + '}}')
    return ('\n'.join(lines) + '\n').encode('utf-8')


# ---------------------------------------------------------------------------------------------------------- client export

def read_client_export(path):
    """The private client export (plugin/CardDbExport.cs, gzip or plain JSON) as {id: normalized entity} with enUS only."""
    raw = Path(path).read_bytes()
    if raw[:2] == b'\x1f\x8b':
        raw = gzip.decompress(raw)
    document = json.loads(raw)
    out = {}
    for card in document['cards']:
        out[card['cardId']] = {'id': card['cardId'], 'dbf': card['dbfId'], 'name': {'enUS': card.get('name', '')},
                               'text': {'enUS': card.get('text', '')},
                               'tags': [[int(k), v] for k, v in card.get('tags', {}).items()],
                               'refs': [[int(k), v] for k, v in card.get('referencedTags', {}).items()]}
    return out


def export_overlay_row(card, shipped):
    """An overlay row as the private gen_card_overlay.py writes it from the export: every tag sorted (zeros kept)."""
    tags, refs = tag_map(card['tags']), tag_map(card['refs'])
    row = make_row(id=card['id'], dbf=card['dbf'], name=card['name']['enUS'], tags=[[n, tags[n]] for n in sorted(tags)],
                   refs=[[n, refs[n]] for n in sorted(refs)] or None, originalId=shipped.get('originalId'),
                   originalDbf=shipped.get('originalDbf'), snapshot=shipped.get('snapshot'))
    return with_text(row, card['text']['enUS'])


def client_export_problems(export, cards, overlay, client_rows):
    """Every overlay row and client row that the export (read_client_export) does not give exactly as shipped."""
    problems = []
    for row in overlay:
        card = export.get(row['id'])
        if card is None or export_overlay_row(card, row) != row:
            problems.append(f'overlay row {row["id"]}: differs from the client export')
    by_id = {row['id']: row for row in cards}
    for card_id in client_rows:
        old = by_id.get(card_id)
        if old is None:
            continue
        card = export.get(card_id)
        try:
            rebuilt = client_row(old, card) if card else None
        except InputError:
            rebuilt = None
        if rebuilt != old:
            problems.append(f'client row {card_id}: differs from the client export')
    return problems


def check_client_export(path, overrides, cards, overlay, client_rows):
    digest = sha256_file(path)
    if digest != overrides['exportSha256']:
        raise InputError(f'--client-export: {path} has SHA-256 {digest}; the card file pins {overrides["exportSha256"]}')
    return client_export_problems(read_client_export(path), cards, overlay, client_rows)


# ------------------------------------------------------------------------------------------------------------------- main

def generate(args):
    overrides = read_json(args.overrides, '--overrides')
    drift = read_json(args.drift, '--drift')
    if overrides['meta'] != args.meta:
        raise InputError(f'{args.overrides} is for meta {overrides["meta"]}, not {args.meta}')
    if drift['exportSha256'] != overrides['exportSha256'] or drift['meta'] != overrides['meta']:
        raise InputError('the drift file and the overrides file name another meta or export')
    base_entities, _, base_subset = load_defs(args.base_defs, overrides['sources']['base']['sha256'], '--base-defs')
    build_entities, build_sha, build_subset = load_defs(args.build_defs, overrides['sources']['build']['sha256'], '--build-defs')
    if base_subset != build_subset:
        raise InputError('--base-defs and --build-defs must both be CardDefs.xml files or both be subsets')
    cards, overlay = build_rows(base_entities, build_entities, overrides, drift['clientRows'], subset=base_subset)
    files = {f'{overrides["meta"]}.json': serialize_facts(overrides['meta'], cards, overlay, overrides['sources']['build']['build'],
                                                          overrides['exportSha256'])}
    for locale, (head, entries) in build_locales(cards, overlay, base_entities, build_entities, overrides, build_sha).items():
        files[f'{overrides["meta"]}.{locale}.json'] = serialize_locale(head, entries)
    return overrides, drift, cards, overlay, files


def write_subset(args):
    """Maintenance: the two exports restricted to some ids, normalized, for debugging a few rows. The output is Blizzard card
    data (names and text in every locale), which no licence of this repository covers: never commit it (NOTICE section 5)."""
    overrides = read_json(args.overrides, '--overrides')
    ids = set(Path(args.ids).read_text(encoding='utf-8').split())
    out = Path(args.write_subset)
    out.mkdir(parents=True, exist_ok=True)
    for role, path in (('base', args.base_defs), ('build', args.build_defs)):
        source = overrides['sources'][role]
        entities, digest, _ = load_defs(path, source['sha256'], f'--{role}-defs')
        chosen = [entity for entity in entities if entity['id'] in ids]
        body = ',\n'.join(dump(entity) for entity in chosen)
        target = out / f'{role}-{source["tag"]}.json'
        target.write_bytes(('{"subsetOf":%s,"entities":[\n%s\n]}\n' % (dump(digest), body)).encode('utf-8'))
        print(f'wrote {target}: {len(chosen)} entities')


def fetch(directory, overrides_path):
    overrides = read_json(overrides_path, '--overrides')
    directory = Path(directory)
    for role in ('base', 'build'):
        source = overrides['sources'][role]
        target = directory / source['tag'] / 'CardDefs.xml'
        target.parent.mkdir(parents=True, exist_ok=True)
        url = FETCH_URL.format(tag=source['tag'])
        print(f'fetch {url} -> {target}')
        with urllib.request.urlopen(url, timeout=600) as response, open(str(target) + '.part', 'wb') as out:
            for block in iter(lambda: response.read(1 << 20), b''):
                out.write(block)
        digest = sha256_file(str(target) + '.part')
        if digest != source['sha256']:
            os.remove(str(target) + '.part')
            raise InputError(f'{url}: SHA-256 {digest}, expected {source["sha256"]}')
        os.replace(str(target) + '.part', target)
    print(f'--base-defs {directory / overrides["sources"]["base"]["tag"] / "CardDefs.xml"} '
          f'--build-defs {directory / overrides["sources"]["build"]["tag"] / "CardDefs.xml"}')


def parse(argv):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--base-defs', help='hsdata CardDefs.xml of the base build (38377)')
    parser.add_argument('--build-defs', help='hsdata CardDefs.xml of the client build (254477)')
    parser.add_argument('--meta', default=META, help='the meta label; picks the default --overrides and --drift (default %(default)s)')
    parser.add_argument('--overrides', help='default facts/generator/<meta>.json')
    parser.add_argument('--drift', help='default facts/drift/<meta>.json')
    parser.add_argument('--out', default=str(ROOT / 'facts'), help='folder to write (or, with --check, to compare)')
    parser.add_argument('--check', action='store_true', help='compare with the files in --out; write nothing')
    parser.add_argument('--client-export', help='private client export (cards.json.gz); with --check, check the overlay against it')
    parser.add_argument('--fetch', metavar='DIR', help='download the two pinned hsdata files into DIR/<tag>/ and exit')
    parser.add_argument('--write-subset', metavar='DIR', help='maintenance: write both exports restricted to --ids into DIR (Blizzard data: do not commit it)')
    parser.add_argument('--ids', help='with --write-subset: a file of card ids, separated by whitespace')
    parser.add_argument('--derive-patches', action='store_true',
                        help='maintenance: rewrite the overrides file\'s patches so the rules reproduce the card file in --out as it is')
    args = parser.parse_args(argv)
    args.overrides = args.overrides or str(ROOT / 'facts' / 'generator' / (args.meta + '.json'))
    args.drift = args.drift or str(ROOT / 'facts' / 'drift' / (args.meta + '.json'))
    if not args.fetch and not (args.base_defs and args.build_defs):
        parser.error('--base-defs and --build-defs are required (or --fetch DIR)')
    return args


def main(argv=None):
    args = parse(argv)
    try:
        if args.fetch:
            fetch(args.fetch, args.overrides)
            return 0
        if args.write_subset:
            write_subset(args)
            return 0
        if args.derive_patches:
            overrides = read_json(args.overrides, '--overrides')
            drift = read_json(args.drift, '--drift')
            base_entities, _, _ = load_defs(args.base_defs, overrides['sources']['base']['sha256'], '--base-defs')
            build_entities, _, _ = load_defs(args.build_defs, overrides['sources']['build']['sha256'], '--build-defs')
            shipped = read_json(Path(args.out) / f'{overrides["meta"]}.json', '--out')
            overrides['patches'] = derive_patches(base_entities, build_entities, overrides, drift['clientRows'], shipped)
            Path(args.overrides).write_bytes(serialize_overrides(overrides))
            print(f'wrote {args.overrides}: {len(overrides["patches"]["base"])} base and {len(overrides["patches"]["overlay"])} overlay patches')
            return 0
        overrides, drift, cards, overlay, files = generate(args)
        out = Path(args.out)
        if args.check:
            stale = []
            for name, data in files.items():
                path = out / name
                if not path.is_file() or path.read_bytes() != data:
                    stale.append(name)
                print(f'{"ok   " if name not in stale else "STALE"} {path}')
            if args.client_export:
                problems = check_client_export(args.client_export, overrides, cards, overlay, drift['clientRows'])
                for problem in problems:
                    print('EXPORT ' + problem)
                stale += problems
            return 1 if stale else 0
        out.mkdir(parents=True, exist_ok=True)
        for name, data in files.items():
            (out / name).write_bytes(data)
            print(f'wrote {out / name} ({len(data)} bytes)')
        return 0
    except (InputError, KeyError, ValueError, ET.ParseError) as error:
        print(f'gen_card_facts.py: {error}', file=sys.stderr)
        return 2


if __name__ == '__main__':
    sys.exit(main())

#!/usr/bin/env python3
"""The combined Wild run's exposure sweep (design D6): what to sweep, and the exclusion list from what the sweep saw.

    wild_sweep.py plan --universe U              per set: universe prints, the ones already proven, the ones to sweep (P lines)
    wild_sweep.py collect --universe U --logs D  read the sweep logs in D; write data/dungeon-run/reference/wild-sweep-v1.txt
                                                 and data/dungeon-run/wild-exclusions-v1.json
    wild_sweep.py exclusions [--check]           write (or compare) the exclusion list from wild-sweep-v1.txt alone

Python 3 standard library only, offline and deterministic: the same inputs give the same bytes.

U is the exposure harness's universe dump (`bash verify/bin/bp.sh wilduniverse`, verify/.out/bp/logs/wilduniverse-1.txt): one
"U card=<id> set=<set> standard=<0|1>" line per print of CombinedUniverse. A print needs no sweep when it is Standard (the ladder
plays it), in the legacy combined pool (catalog-v1.json "cards": the combined mode's own suites play it) or played in a Wild
exposure record (verify/baseline/bp/bp-wildset-*-a.txt and bp-wildcard-*-a.txt, a C line with played > 0).

D holds one stdout file per harness run (<name>.txt, ending with its S line) and its stderr (<name>.err.txt): the set's
`bp.sh wildset <SET> 1` with ONLY=<the set's sweep ids>, then `bp.sh wildcard` rounds over the cards still unplayed. A run that
died (a stack overflow) left <name>.crash<g>.txt / .err.txt, the GAME=<g> trace of that game <name>.trace<g>.err.txt, and was
rerun with SKIP=..,<g> (that game's G line then reads "result=FAULT aborted"). A game's fault, fallback or swallowed leaf exception
is pinned on a card by, in order: the card a wildcard game holds in the opening hand; the one sweep card the fault's message
names; the sweep card of the fault's last task (its source: a played card, a location, an Old God); the one suspect (a sweep
card played in that game) whose card script is in the engine CardSets class the fault's stack frames name most often. An
incident no rule pins is pinned by a wildcard incident of the same kind on one of its suspects, or else listed as unattributed
(and `collect` exits 1). A swept card no game played is "unplayable"; a card no harness deck could hold says why. The exclusion
list holds every pinned card (reason fault, fallback or swallowed, the first by that order) and every unplayable card, each with
one evidence line: set, seed, run, game, message.
"""
import argparse
import glob
import json
import re
import sys
from collections import OrderedDict
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CARDSETS = ROOT / 'engine' / 'SabberStoneCore' / 'src' / 'CardSets'
CATALOG = ROOT / 'data' / 'dungeon-run' / 'catalog-v1.json'
RECORDS = ROOT / 'verify' / 'baseline' / 'bp'
SUMMARY = ROOT / 'data' / 'dungeon-run' / 'reference' / 'wild-sweep-v1.txt'
EXCLUSIONS = ROOT / 'data' / 'dungeon-run' / 'wild-exclusions-v1.json'
REASONS = ['fault', 'fallback', 'swallowed', 'unplayable']
# Cards a harness deck can never draw or play although they work, each with the suite that proves it through the run setup.
# They are never listed as unplayable; a fault, fallback or swallowed exception pinned on one still excludes it.
PROVEN_ELSEWHERE = {
    'DMF_254': 'Start of Game breaks it into its four pieces before the first draw, so no harness game draws it; '
               'c-wild-admit S plays it through the run setup',
    # Drawn but never played by the sweep (10-12 Mana, or no friendly Divine Shield minion in its games); each is played once
    # through the run setup with its cost or condition met (owner's answer to Q49).
    'SC_756': 'the sweep never reached its 12 Mana; c-wild-admit P1 plays it and its four Interceptors through the run setup',
    'SC_758': 'the sweep never reached its 12 Mana; c-wild-admit P2 plays it through the run setup',
    'SC_762': 'the sweep never reached its 12 Mana; c-wild-admit P3 plays it and its Deathrattle through the run setup',
    'ETC_320': 'the sweep never had a friendly Divine Shield minion for it; c-wild-admit P4 casts it through the run setup',
}
GENERATED_BY = ('tools/wild_sweep.py exclusions from data/dungeon-run/reference/wild-sweep-v1.txt (the combined Wild run\'s '
                'exposure sweep, design D6); never hand-edited')


def fields(line):
    """The key=value words of a harness line."""
    return dict(w.split('=', 1) for w in line.split() if '=' in w)


def read_universe(path):
    prints = []
    for line in Path(path).read_text(encoding='utf-8').splitlines():
        if line.startswith('U '):
            f = fields(line)
            prints.append((f['card'], f['set'], f['standard'] == '1'))
    if not prints:
        sys.exit('no U line in ' + str(path))
    return prints


def exposed_by_records():
    played = set()
    for path in sorted(glob.glob(str(RECORDS / 'bp-wildset-*-a.txt')) + glob.glob(str(RECORDS / 'bp-wildcard-*-a.txt'))):
        for line in Path(path).read_text(encoding='utf-8').splitlines():
            if line.startswith('C card='):
                f = fields(line)
                if int(f.get('played', '0')) > 0:
                    played.add(f['card'])
    return played


def plan(universe_path):
    """Per set, in universe order: (counts, sweep ids)."""
    legacy = set(json.loads(CATALOG.read_text(encoding='utf-8'))['cards'])
    exposed = exposed_by_records()
    sets = OrderedDict()
    for card, set_name, standard in read_universe(universe_path):
        counts, ids = sets.setdefault(set_name, (OrderedDict((k, 0) for k in ['universe', 'standard', 'legacy', 'exposed', 'sweep']), []))
        counts['universe'] += 1
        kind = 'standard' if standard else 'legacy' if card in legacy else 'exposed' if card in exposed else 'sweep'
        counts[kind] += 1
        if kind == 'sweep':
            ids.append(card)
    return sets


def cmd_plan(args):
    total = OrderedDict()
    for set_name, (counts, ids) in plan(args.universe).items():
        for k, v in counts.items():
            total[k] = total.get(k, 0) + v
        print('P set=' + set_name + ' ' + ' '.join(k + '=' + str(v) for k, v in counts.items()) + ' ids=' + ','.join(ids))
    print('T ' + ' '.join(k + '=' + str(v) for k, v in total.items()))


# ---- collect: the sweep logs

class Incident:
    def __init__(self, kind, set_name, run, game, seed, message):
        self.kind, self.set_name, self.run, self.game, self.seed, self.message = kind, set_name, run, game, seed, message
        self.card = None
        self.suspects = []
        self.side = {}          # 'p1' / 'p2' -> the sweep cards that side played
        self.cards = []         # every card the incident is pinned on (one, or the shared-suspect rule's)
        self.frames = []

    def evidence(self):
        return '%s seed=%s %s g%s: %s' % (self.set_name, self.seed, self.run, self.game, self.message)


def read_run(stdout_path, sweep_of_set):
    """One harness run: its set, per-card counts, game lines and incidents."""
    run = Path(stdout_path).name[:-len('.txt')]
    lines = Path(stdout_path).read_text(encoding='utf-8').splitlines()
    err_path = Path(str(stdout_path)[:-len('.txt')] + '.err.txt')
    err = err_path.read_text(encoding='utf-8').splitlines() if err_path.exists() else []
    summary = [l for l in lines if l.startswith('S set=')]
    if len(summary) != 1:
        sys.exit(run + ': no S line (the run did not finish)')
    set_name = fields(summary[0])['set']
    sweep = sweep_of_set.get(set_name, set())
    cards = {}
    for l in lines:
        if l.startswith('C card=') and 'decks=' in l:
            f = fields(l)
            cards[f['card']] = (int(f['decks']), int(f['drawn']), int(f['played']))
    games = {}
    deck_faults = []
    for l in lines:
        if not l.startswith('G '):
            continue
        f = fields(l)
        if 'result=FAULT deck:' in l:
            deck_faults.append(l)
        elif 'g' in f:
            games[f['g']] = (f, l)
    context, faultmsg, faultat, fallbacks, swallowed = {}, {}, {}, {}, {}
    for l in err:
        m = re.match(r'\s*(CONTEXT|FAULTMSG|FAULTAT|SWALLOWED|FALLBACK|SNAPFAIL) g(\d+)\b\s*(.*)', l)
        if not m:
            continue
        kind, g, rest = m.groups()
        if kind == 'CONTEXT':
            context[g] = fields(rest)
        elif kind == 'FAULTMSG':
            faultmsg.setdefault(g, []).append(rest)
        elif kind == 'FAULTAT':
            faultat.setdefault(g, []).append(rest)
        elif kind == 'SWALLOWED':
            swallowed.setdefault(g, []).append(rest)
        elif kind == 'FALLBACK':
            fallbacks.setdefault(g, []).append(rest)
        elif kind == 'SNAPFAIL':
            faultmsg.setdefault(g, []).append('snapfail ' + rest)
    incidents = []
    for g, (f, line) in games.items():
        found = []
        if 'result=FAULT' in line:
            found.append(('fault', line.split('result=FAULT', 1)[1].split(' fallbacks=')[0].strip()))
        if 'snapfail=' in line:
            found.append(('fault', 'snapfail ' + (faultmsg.get(g) or [''])[-1]))
        for rest in fallbacks.get(g, []):
            found.append(('fallback', rest))
        for rest in swallowed.get(g, []):
            found.append(('swallowed', rest))
        for kind, message in found:
            inc = Incident(kind, set_name, run, g, f['seed'], ' '.join(message.split())[:160])
            ctx = context.get(g, {})
            frames = faultat.get(g, []) + ([message] if message.startswith('snapfail') else [])
            if not ctx.get('p1played') and not ctx.get('p2played'):
                # A snapfail before the CONTEXT line covered it: the GAME=<g> rerun's CONTEXT names the played cards.
                ctx = dict(traced_context(stdout_path, g), last=ctx.get('last', '-'))
            inc.side = {p: [c for c in ctx.get(p + 'played', '').split(',') if c in sweep] for p in ('p1', 'p2')}
            inc.frames = frames
            inc.suspects = inc.side['p1'] + inc.side['p2']
            frames += traced_frames(stdout_path, g, message)
            if 'result=FAULT aborted' in line:
                inc.message, trace, frames = aborted(stdout_path, g)
                ctx = {'last': trace[-1] if trace else '-'}
                inc.suspects = [t.split(':', 1)[1] for t in trace if t.startswith('PLAY_CARD:') and t.split(':', 1)[1] in sweep]
                inc.side = {}
                inc.frames = frames
            if 'card' in f:
                inc.card = f['card']
            else:
                named = [c for c in sweep if re.search(r'\b' + re.escape(c) + r'\b', ' '.join(faultmsg.get(g, [])))]
                last = ctx.get('last', '-')
                last_card = last.split(':', 1)[1] if ':' in last else None
                if kind == 'fault' and len(named) == 1:
                    inc.card = named[0]
                elif kind == 'fault' and last_card in sweep:
                    inc.card = last_card
                else:
                    inc.card = by_stack(frames, inc.suspects)
            incidents.append(inc)
    return set_name, cards, len(games), incidents, deck_faults


_SCRIPT_CLASSES = None


def script_classes():
    """Engine card-script class name -> the card ids its file names (string literals)."""
    global _SCRIPT_CLASSES
    if _SCRIPT_CLASSES is None:
        _SCRIPT_CLASSES = {}
        for path in sorted(CARDSETS.rglob('*.cs')):
            text = path.read_text(encoding='utf-8', errors='replace')
            ids = set(re.findall(r'"([A-Za-z0-9]+_[A-Za-z0-9_]+)"', text))
            for name in re.findall(r'\bclass\s+(\w+)', text):
                _SCRIPT_CLASSES.setdefault(name, set()).update(ids)
    return _SCRIPT_CLASSES


def by_stack(frames, suspects):
    """The suspect a fault's stack frames point at: the CardSets classes the frames name, most frames first (a stack overflow's
    recursion repeats its own), and the first of them whose file names exactly one suspect gives it; None when none does."""
    counts = OrderedDict()
    for frame in frames:
        m = re.search(r'SabberStoneCore\.CardSets\.[\w.]*?(\w+)(?:\+|\.<|\.\w+\()', frame)
        if m:
            counts[m.group(1)] = counts.get(m.group(1), 0) + 1
    for name in sorted(counts, key=lambda n: -counts[n]):
        hits = sorted(c for c in set(suspects) if c in script_classes().get(name, ()))
        if len(hits) == 1:
            return hits[0]
    return None


def traced_context(stdout_path, g):
    """The CONTEXT line of game g in the run's GAME=<g> rerun (<name>.trace<g>.err.txt), as fields; empty without one."""
    path = Path('%s.trace%s.err.txt' % (str(stdout_path)[:-len('.txt')], g))
    if path.exists():
        for l in path.read_text(encoding='utf-8').splitlines():
            m = re.match(r'\s*CONTEXT g%s\b\s*(.*)' % g, l)
            if m:
                return fields(m.group(1))
    return {}


def traced_frames(stdout_path, g, message):
    """The frames of the exceptions in game g's GAME=<g> rerun (FIRSTCHANCE / FIRSTAT) whose type and message the incident's has."""
    path = Path('%s.trace%s.err.txt' % (str(stdout_path)[:-len('.txt')], g))
    if not path.exists():
        return []
    want = re.sub(r'\s+', '', re.sub(r'^(p\d t\d+: |\d+ x |snapfail (snapfail )?t\d+: )', '', message))
    frames, keep = [], False
    for l in path.read_text(encoding='utf-8').splitlines():
        m = re.match(r'\s*FIRSTCHANCE g%s (.*)' % g, l)
        if m:
            keep = re.sub(r'\s+', '', m.group(1)) == want
        elif keep and re.match(r'\s*FIRSTAT g%s ' % g, l):
            frames.append(l.strip())
    return frames


def aborted(stdout_path, g):
    """A game that killed its run (SKIP): the dead run's message and the GAME=g trace's tasks (type:card), in order."""
    base = str(stdout_path)[:-len('.txt')]
    message = 'the process died'
    frames = []
    crash = Path('%s.crash%s.err.txt' % (base, g))
    if crash.exists():
        frames = [l for l in crash.read_text(encoding='utf-8').splitlines() if l.startswith('   at ')]
        last = [l.strip() for l in crash.read_text(encoding='utf-8').splitlines()
                if l.strip() and not l.startswith('   at ') and not re.match(r'\s*(CONTEXT|FAULTMSG|FAULTAT|SWALLOWED|FALLBACK|SNAPFAIL|TRACE) ', l)]
        message = 'process died: ' + (last[0] if last else 'no message (stopped by the time limit)')
    trace_path = Path('%s.trace%s.err.txt' % (base, g))
    trace = []
    if trace_path.exists():
        for l in trace_path.read_text(encoding='utf-8').splitlines():
            m = re.match(r'\s*TRACE g%s t\d+ (\S+)' % g, l)
            if m:
                trace.append(m.group(1))
    return ' '.join(message.split())[:160], trace, frames


def signature(inc):
    """An incident's exception, its type and message without the side, turn or count: "p1 t7: X:msg", "2 x X: msg", "X: msg"."""
    text = re.sub(r'^(p\d t\d+: |\d+ x |snapfail (snapfail )?t\d+: )', '', inc.message)
    return re.sub(r'\s+', '', text)


def run_commands(path):
    """The sweep driver's commands.txt ("<time> <name>: <env> bash verify/bin/bp.sh ..."): the last command of each run name,
    with a set's ONLY list written as the plan's name for it."""
    commands = {}
    if path.exists():
        for line in path.read_text(encoding='utf-8').splitlines():
            m = re.match(r'\S+ (\S+): (.*bash verify/bin/bp\.sh .*)', line)
            if m:
                cmd = re.sub(r'ONLY=\S+', 'ONLY=<SET sweep ids>', m.group(2))
                commands[m.group(1)] = cmd
    return commands


def cmd_collect(args):
    sets = plan(args.universe)
    sweep_of_set = {s: set(ids) for s, (_, ids) in sets.items()}
    totals = {}       # card -> [decks, drawn, played]
    runs_of = {}      # card -> the runs a deck of which held it
    incidents, deck_faults, runs = [], [], []
    for path in sorted(glob.glob(str(Path(args.logs) / 'wild*-*.txt'))):
        if path.endswith('.err.txt') or '.crash' in path or '.trace' in path:
            continue
        set_name, cards, games, found, decks = read_run(path, sweep_of_set)
        runs.append((Path(path).name[:-4], set_name, games, len(found)))
        for card, (d, dr, p) in cards.items():
            if d:
                runs_of.setdefault(card, []).append(Path(path).name[:-4])
            t = totals.setdefault(card, [0, 0, 0])
            t[0] += d; t[1] += dr; t[2] += p
        incidents.extend(found)
        deck_faults.extend((set_name, l) for l in decks)
    # A wildset incident no rule pinned: a pinned incident (a wildcard round over its suspects) on one of its suspects pins it, one
    # with the same exception first (type and message, whatever the kind), else one of the same kind.
    pinned = [i for i in incidents if i.card is not None]
    unattributed = []
    for inc in incidents:
        if inc.card is None:
            # (no suspects: a snapfail whose game left no CONTEXT; the same exception pinned in the same set pins it)
            same = [i.card for i in pinned if (i.card in inc.suspects or not inc.suspects and i.set_name == inc.set_name)
                    and signature(i) == signature(inc)]
            kind = [i.card for i in pinned if i.card in inc.suspects and i.kind == inc.kind]
            # (no suspects at all: the stack rule over the cards already pinned in the set)
            stack = None if inc.suspects else by_stack(inc.frames, [i.card for i in pinned if i.set_name == inc.set_name])
            if same or kind or stack:
                inc.card = (same or kind or [stack])[0]
            else:
                unattributed.append(inc)
    # Still unpinned after the narrowing rounds: the incidents of one set with the same exception are pinned on the sweep cards
    # every one of their games shares (a fallback: the cards the side that fell back played; else both sides'), or, when their
    # games share none, on all of each game's.
    groups = OrderedDict()
    for inc in unattributed:
        groups.setdefault((inc.set_name, signature(inc)), []).append(inc)
    shared_rule = []
    for (set_name, _), group in groups.items():
        def cards_of(i):
            side = re.match(r'(p[12]) t\d+: ', i.message) if i.kind == 'fallback' else None
            return set(i.side.get(side.group(1), []) if side and i.side else i.suspects)
        common = set.intersection(*[cards_of(i) for i in group])
        for inc in group:
            inc.cards = sorted(common or cards_of(inc))
            if inc.cards:
                inc.card = inc.cards[0]
                shared_rule.append(inc)
    unattributed = [i for i in unattributed if not i.cards]
    out = []
    out.append('# The combined Wild run\'s exposure sweep (design D6), generated by tools/wild_sweep.py collect; never hand-edited.')
    out.append('# Per set: universe prints, those proven elsewhere (standard, legacy pool, Wild exposure records), swept, played, excluded.')
    out.append('# Per card: R set card decks drawn played (decks = games it was in a deck for). Incidents: I kind card set seed run game message.')
    out.append('# Runs: N name set games incidents command (from the working tree root; ONLY=<SET sweep ids> is the plan\'s list).')
    out.append('# Exclusions: X card reason evidence (tools/wild_sweep.py exclusions reads them).')
    excluded = OrderedDict()
    order = {r: i for i, r in enumerate(REASONS)}
    for inc in sorted((i for i in incidents if i.card), key=lambda i: (order[i.kind], i.set_name, i.run, int(i.game))):
        for card in inc.cards or [inc.card]:
            if card not in excluded:
                excluded[card] = (inc.kind, inc.evidence() + (' (shared by every game with this exception)' if inc.cards else ''))
    for set_name, (counts, ids) in sets.items():
        for card in ids:
            if card not in excluded and card not in PROVEN_ELSEWHERE and totals.get(card, [0, 0, 0])[2] == 0:
                d, dr, _ = totals.get(card, [0, 0, 0])
                why = 'drawn %d times in %d decks, never played' % (dr, d) if d else 'no deck could hold it'
                deck = [l for s, l in deck_faults if s == set_name and card in l]
                if deck and not d:
                    why += ' (' + ' '.join(deck[0].split('result=FAULT', 1)[1].split())[:120] + ')'
                where = runs_of.get(card, [])
                if where:
                    why += ' (runs %s%s; seed = SEED_BASE + game)' % (','.join(where[:4]), ',...' if len(where) > 4 else '')
                excluded[card] = ('unplayable', '%s: %s' % (set_name, why))
    for set_name, (counts, ids) in sets.items():
        played = sum(1 for c in ids if totals.get(c, [0, 0, 0])[2] > 0)
        by_reason = OrderedDict((r, sum(1 for c in ids if c in excluded and excluded[c][0] == r)) for r in REASONS)
        out.append('P set=%s %s played=%d excluded=%d %s' % (set_name, ' '.join(k + '=' + str(v) for k, v in counts.items()), played,
                                                          sum(by_reason.values()), ' '.join(k + '=' + str(v) for k, v in by_reason.items())))
    for set_name, (counts, ids) in sets.items():
        for card in ids:
            d, dr, p = totals.get(card, [0, 0, 0])
            out.append('R %s %s %d %d %d' % (set_name, card, d, dr, p))
    for inc in incidents:
        out.append('I %s %s %s' % (inc.kind, ','.join(inc.cards) if inc.cards else inc.card or '?', inc.evidence()))
    commands = run_commands(Path(args.logs) / 'commands.txt')
    for name, set_name, games, n in runs:
        out.append('N %s %s %d %d %s' % (name, set_name, games, n, commands.get(name, '-')))
    for card, (reason, evidence) in excluded.items():
        out.append('X %s %s %s' % (card, reason, evidence))
    SUMMARY.parent.mkdir(parents=True, exist_ok=True)
    SUMMARY.write_text('\n'.join(out) + '\n', encoding='utf-8', newline='\n')
    write_exclusions(read_exclusions_from_summary(), check=False)
    for inc in unattributed:
        print('UNATTRIBUTED %s suspects=%s' % (inc.evidence(), ','.join(inc.suspects)))
    print('swept %d, played %d, excluded %d (%s), unattributed incidents %d' % (
        sum(len(ids) for _, ids in sets.values()), sum(1 for _, ids in sets.values() for c in ids if totals.get(c, [0, 0, 0])[2] > 0),
        len(excluded), ', '.join('%s %d' % (r, sum(1 for v in excluded.values() if v[0] == r)) for r in REASONS), len(unattributed)))
    return 1 if unattributed else 0


# ---- exclusions: the JSON from the summary

def read_exclusions_from_summary():
    rows = []
    for line in SUMMARY.read_text(encoding='utf-8').splitlines():
        if line.startswith('X '):
            _, card, reason, evidence = line.split(' ', 3)
            if reason not in REASONS:
                sys.exit('unknown reason ' + reason + ' for ' + card)
            rows.append((card, reason, evidence))
    rows.sort(key=lambda r: r[0])
    return rows


def render(rows):
    lines = ['{"schemaVersion":1,', '"generatedBy":' + json.dumps(GENERATED_BY) + ',', '"cards":[']
    for i, (card, reason, evidence) in enumerate(rows):
        lines.append(json.dumps(OrderedDict([('id', card), ('reason', reason), ('evidence', evidence)]), separators=(',', ':'))
                     + (',' if i + 1 < len(rows) else ''))
    lines.append(']}')
    return '\n'.join(lines) + '\n'


def write_exclusions(rows, check):
    text = render(rows)
    if check:
        if EXCLUSIONS.read_text(encoding='utf-8') != text:
            print('wild-exclusions-v1.json differs from wild-sweep-v1.txt: run tools/wild_sweep.py exclusions')
            return 1
        print('wild-exclusions-v1.json matches wild-sweep-v1.txt (%d cards)' % len(rows))
        return 0
    EXCLUSIONS.write_text(text, encoding='utf-8', newline='\n')
    return 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='cmd', required=True)
    p = sub.add_parser('plan'); p.add_argument('--universe', required=True)
    c = sub.add_parser('collect'); c.add_argument('--universe', required=True); c.add_argument('--logs', required=True)
    e = sub.add_parser('exclusions'); e.add_argument('--check', action='store_true')
    args = ap.parse_args()
    if args.cmd == 'plan':
        cmd_plan(args)
        return 0
    if args.cmd == 'collect':
        return cmd_collect(args)
    return write_exclusions(read_exclusions_from_summary(), args.check)


if __name__ == '__main__':
    sys.exit(main())

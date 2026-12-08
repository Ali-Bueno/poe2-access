"""What a patch changed in the host's catalogs, and what of it breaks the plugin.

The host regenerates ~40 catalogs (JSON and text) from the game's files with `Poe2Access.exe data <game folder>`.
This compares two such folders and writes a readable report:

    py -I -X utf8 tools/research/gamedata/catalogdiff.py <old catalog folder> <new catalog folder> <report folder> [code root]

Writes to the report folder:
  summary.txt          per catalog: records added / removed / changed; files added or gone; the references line
  <name>.txt           per catalog (lang/de.json is lang_de.txt): the specific view first, where one exists (passive tree,
                       Atlas and endgame, gems, monsters and bosses, areas, items, UI), then the generic diff
  mod-references.txt   string literals of Poe2Accessibility/**/*.cs and host/**/*.cs that the OLD catalogs hold (as a key,
                       a value, a text-line field) and the NEW ones no longer do, with file:line. This is what breaks
                       the mod. [code root] defaults to the repository this script is in.

The generic diff: a dict with many keys is a table of records keyed by its keys (added, removed, changed with the changed
fields old -> new); a list of dicts is keyed by the first of id / name / arm / stats / screen+id ... that is unique, else
compared as a multiset; a list of plain values is a set; a language object ({de, en, es, ...}) is diffed in full in `en`
and only counted in the others; a text catalog is keyed by its lines' first field (tab, `|`, `=`, space) when that is
unique, else a set of lines. Each section is cut at CAP entries, then a count.
"""

import bisect
import collections
import json
import os
import re
import sys
import time

CAP = 300
LANGS = {"de", "en", "es", "fr", "ja", "ko", "pt", "ru", "th", "zh-TW"}
RECORDS_MIN = 12  # a dict with more keys than this is a table of records
KEY_FIELDS = [("id",), ("name",), ("arm",), ("stats",), ("key",), ("screen", "id"), ("screen", "id", "parentId"),
              ("screen", "id", "parentId", "className")]


# ---------------------------------------------------------------- helpers

def short(v, limit=90):
    if isinstance(v, str):
        s = v
    else:
        s = json.dumps(v, ensure_ascii=False, sort_keys=True, separators=(",", ":"))
    s = s.replace("\n", "\\n")
    return s if len(s) <= limit else s[:limit - 1] + "…"


def is_lang(d):
    return isinstance(d, dict) and len(d) >= 3 and "en" in d and all(k in LANGS for k in d)


class Sink:
    """Collects the lines of one catalog by section; `keep=False` only counts."""

    def __init__(self, keep=True):
        self.keep = keep
        self.sections = collections.OrderedDict()
        self.counts = collections.Counter()

    def add(self, kind, path, text):
        self.counts[kind] += 1
        if self.keep:
            self.sections.setdefault((path, kind), []).append(text)

    def note(self, path, text):
        if self.keep:
            self.sections.setdefault((path, "note"), []).append(text)

    def render(self):
        out = []
        for (path, kind), lines in self.sections.items():
            out.append("== %s  [%s %d]" % (path or "(root)", kind, len(lines)))
            for ln in lines[:CAP]:
                out.append("  " + ln)
            if len(lines) > CAP:
                out.append("  ... and %d more" % (len(lines) - CAP))
            out.append("")
        return out


def brief(o, n, depth=0):
    """The change of one record as a short text."""
    if isinstance(o, dict) and isinstance(n, dict):
        if is_lang(o) and is_lang(n):
            if o.get("en") != n.get("en"):
                return "en: " + brief(o.get("en"), n.get("en"), depth + 1)
            return "(other languages)"
        parts = []
        keys = list(o) + [k for k in n if k not in o]
        for k in keys:
            if k not in n:
                parts.append("-%s" % k)
            elif k not in o:
                parts.append("+%s=%s" % (k, short(n[k], 50)))
            elif o[k] != n[k]:
                parts.append("%s: %s" % (k, brief(o[k], n[k], depth + 1)))
        text = "; ".join(parts[:6]) + ("; ..." if len(parts) > 6 else "")
        return short(text, 220)
    if isinstance(o, list) and isinstance(n, list) and all(not isinstance(x, (dict, list)) for x in o + n):
        a = [x for x in n if x not in o]
        r = [x for x in o if x not in n]
        text = ""
        if a:
            text += "+" + short(a, 60)
        if r:
            text += (" " if text else "") + "-" + short(r, 60)
        return text or "(order)"
    return "%s -> %s" % (short(o, 60), short(n, 60))


def list_key(lo, ln):
    """The key fields that identify the records of two lists, or None."""
    if not lo and not ln:
        return None
    for fields in KEY_FIELDS:
        ok = True
        seen = [set(), set()]
        for i, lst in enumerate((lo, ln)):
            for e in lst:
                if not isinstance(e, dict) or any(f not in e for f in fields):
                    ok = False
                    break
                k = tuple(json.dumps(e[f], sort_keys=True) for f in fields)
                if k in seen[i]:
                    ok = False
                    break
                seen[i].add(k)
            if not ok:
                break
        if ok:
            return fields
    return None


def canon(e):
    return e if isinstance(e, str) else json.dumps(e, ensure_ascii=False, sort_keys=True, separators=(",", ":"))


def diff(o, n, path, sink):
    if o == n:
        return
    if isinstance(o, dict) and isinstance(n, dict):
        if is_lang(o) or is_lang(n):
            diff(o.get("en"), n.get("en"), path + ".en" if path else "en", sink)
            for lg in sorted(set(o) | set(n)):
                if lg == "en":
                    continue
                if lg not in o or lg not in n:
                    sink.add("added" if lg in n else "removed", path + ".languages", lg)
                    continue
                cs = Sink(keep=False)
                diff(o[lg], n[lg], path, cs)
                if cs.counts:
                    sink.note(path + ".other-languages", "%s: +%d -%d ~%d" % (
                        lg, cs.counts["added"], cs.counts["removed"], cs.counts["changed"]))
            return
        if max(len(o), len(n)) > RECORDS_MIN:
            for k in n:
                if k not in o:
                    sink.add("added", path, "%s: %s" % (k, short(n[k])))
            for k in o:
                if k not in n:
                    sink.add("removed", path, "%s: %s" % (k, short(o[k])))
                elif o[k] != n[k]:
                    sink.add("changed", path, "%s: %s" % (k, brief(o[k], n[k])))
            return
        for k in list(o) + [k for k in n if k not in o]:
            p = path + "." + k if path else k
            if k not in n:
                sink.add("removed", p, short(o[k]))
            elif k not in o:
                sink.add("added", p, short(n[k]))
            else:
                diff(o[k], n[k], p, sink)
        return
    if isinstance(o, list) and isinstance(n, list):
        fields = list_key(o, n)
        if fields:
            def kf(e):
                return tuple(json.dumps(e[f], ensure_ascii=False) for f in fields)
            kname = "+".join(fields)
            om = {kf(e): e for e in o}
            nm = {kf(e): e for e in n}
            for k, e in nm.items():
                if k not in om:
                    sink.add("added", path, "%s=%s: %s" % (kname, ",".join(k), short(e, 160)))
            for k, e in om.items():
                if k not in nm:
                    sink.add("removed", path, "%s=%s: %s" % (kname, ",".join(k), short(e, 160)))
                elif e != nm[k]:
                    sink.add("changed", path, "%s: %s" % (",".join(k), brief(e, nm[k])))
            return
        co = collections.Counter(canon(e) for e in o)
        cn = collections.Counter(canon(e) for e in n)
        for k, c in (cn - co).items():
            sink.add("added", path, short(k, 160) + (" x%d" % c if c > 1 else ""))
        for k, c in (co - cn).items():
            sink.add("removed", path, short(k, 160) + (" x%d" % c if c > 1 else ""))
        return
    sink.add("changed", path, "%s -> %s" % (short(o, 70), short(n, 70)))


# ---------------------------------------------------------------- text catalogs

SPLITTERS = [
    ("tab", lambda s: s.split("\t", 1) if "\t" in s else None),
    ("pipe2", lambda s: (lambda p: ["|".join(p[:2]), "|".join(p[2:])] if len(p) > 2 else None)(s.split("|"))),
    ("pipe1", lambda s: s.split("|", 1) if "|" in s else None),
    ("eq", lambda s: s.split("=", 1) if "=" in s else None),
    ("space2", lambda s: (lambda p: [" ".join(p[:2]), " ".join(p[2:])] if len(p) > 2 else None)(s.split(" "))),
    ("space", lambda s: s.split(" ", 1) if " " in s else None),
]


def text_lines(path):
    with open(path, encoding="utf-8", errors="replace") as f:
        return [ln.rstrip("\r\n") for ln in f if ln.strip() and not ln.startswith("#")]


def diff_text(lo, ln, sink):
    chosen = None
    for name, fn in SPLITTERS:
        maps = []
        ok = True
        for lines in (lo, ln):
            m = {}
            hit = 0
            for s in lines:
                kv = fn(s)
                if kv is None:
                    continue
                hit += 1
                if kv[0] in m:
                    ok = False
                    break
                m[kv[0]] = kv[1]
            if not ok or (lines and hit < 0.95 * len(lines)) or hit != len(lines):
                ok = False
                break
            maps.append(m)
        if ok:
            chosen = (name, maps)
            break
    if chosen:
        name, (om, nm) = chosen
        sink.note("lines", "keyed by %s" % name)
        for k, v in nm.items():
            if k not in om:
                sink.add("added", "lines", short(k + " | " + v, 200))
        for k, v in om.items():
            if k not in nm:
                sink.add("removed", "lines", short(k + " | " + v, 200))
            elif v != nm[k]:
                sink.add("changed", "lines", "%s: %s -> %s" % (short(k, 70), short(v, 70), short(nm[k], 70)))
        return
    co, cn = collections.Counter(lo), collections.Counter(ln)
    for s in (cn - co):
        sink.add("added", "lines", short(s, 200))
    for s in (co - cn):
        sink.add("removed", "lines", short(s, 200))


# ---------------------------------------------------------------- specific views

def listed(out, title, items, cap=CAP):
    out.append("%s (%d)" % (title, len(items)))
    for it in items[:cap]:
        out.append("  " + it)
    if len(items) > cap:
        out.append("  ... and %d more" % (len(items) - cap))


def dget(d, *ks):
    for k in ks:
        if not isinstance(d, dict):
            return {}
        d = d.get(k, {})
    return d


def node_kind(flags):
    if "a" in flags:
        return "ascendancy start" if "s" in flags else ("ascendancy notable" if "n" in flags else "ascendancy")
    if "s" in flags:
        return "class start"
    for c, name in (("k", "keystone"), ("j", "jewel socket"), ("n", "notable"), ("i", "mastery")):
        if c in flags:
            return name
    return "small"


def view_passive(o, n):
    out = ["#### Passive tree"]
    names_o, names_n = dget(o, "names", "en"), dget(n, "names", "en")

    def parse(d, names):
        r = {}
        for nid, v in d.get("nodes", {}).items():
            key, _, flags = v.partition("|")
            r[nid] = (key, flags, names.get(key, ""))
        return r
    po, pn = parse(o, names_o), parse(n, names_n)
    out.append("nodes: %d -> %d" % (len(po), len(pn)))
    for label, a, b in (("added", pn, po), ("removed", po, pn)):
        by = collections.defaultdict(list)
        for nid, (key, flags, nm) in a.items():
            if nid not in b:
                by[node_kind(flags)].append("%s  %s  [%s]" % (nid, nm or "(no name)", key))
        out.append("")
        out.append("nodes %s by kind: %s" % (label, ", ".join("%s %d" % (k, len(v)) for k, v in sorted(by.items())) or "none"))
        for k in ("keystone", "notable", "jewel socket", "ascendancy start", "ascendancy notable", "ascendancy",
                  "class start", "mastery", "small"):
            if k in by:
                listed(out, "  %s %s" % (label, k), sorted(by[k], key=lambda s: s.split("  ")[1]), 60 if k == "small" else CAP)
    ren, kindch, keych = [], [], []
    for nid in po:
        if nid not in pn:
            continue
        (ko, fo, no), (kn, fn, nn) = po[nid], pn[nid]
        if no != nn:
            ren.append("%s: %r -> %r  [%s]" % (nid, no, nn, kn))
        if node_kind(fo) != node_kind(fn):
            kindch.append("%s %s: %s -> %s" % (nid, nn or kn, node_kind(fo), node_kind(fn)))
        if ko != kn:
            keych.append("%s: %s -> %s" % (nid, ko, kn))
    out.append("")
    listed(out, "nodes renamed (English name changed, node kept)", ren)
    listed(out, "nodes whose kind changed", kindch)
    listed(out, "nodes whose internal key changed", keych)

    def edges(d):
        e = set()
        for a, bs in d.get("links", {}).items():
            for b in bs:
                e.add((a, str(b)) if a < str(b) else (str(b), a))
        return e
    eo, en_ = edges(o), edges(n)
    kept = set(po) & set(pn)
    sur_add = [e for e in en_ - eo if e[0] in kept and e[1] in kept]
    sur_rem = [e for e in eo - en_ if e[0] in kept and e[1] in kept]
    out.append("")
    out.append("links (undirected): %d -> %d; added %d, removed %d; between nodes that kept existing: +%d -%d"
               % (len(eo), len(en_), len(en_ - eo), len(eo - en_), len(sur_add), len(sur_rem)))
    if sur_add or sur_rem:
        nm = lambda i: (pn.get(i) or po.get(i) or ("?", "", ""))[2] or i
        listed(out, "  links added between surviving nodes", ["%s - %s" % (nm(a), nm(b)) for a, b in sorted(sur_add)], 80)
        listed(out, "  links removed between surviving nodes", ["%s - %s" % (nm(a), nm(b)) for a, b in sorted(sur_rem)], 80)

    out.append("")
    so, sn = o.get("starts", {}), n.get("starts", {})
    out.append("class starts: %d -> %d" % (len(so), len(sn)))
    for k in sn:
        if k not in so:
            out.append("  added start node %s: %s" % (k, ", ".join(sn[k])))
        elif so[k] != sn[k]:
            out.append("  start node %s: %s -> %s" % (k, so[k], sn[k]))
    for k in so:
        if k not in sn:
            out.append("  removed start node %s: %s" % (k, ", ".join(so[k])))
    co, cn = dget(o, "classes", "en"), dget(n, "classes", "en")
    for k in cn:
        if k not in co:
            out.append("  class added: %s = %s" % (k, cn[k]))
        elif co[k] != cn[k]:
            out.append("  class renamed: %s: %s -> %s" % (k, co[k], cn[k]))
    for k in co:
        if k not in cn:
            out.append("  class removed: %s = %s" % (k, co[k]))

    def asc(d, p):
        t = collections.defaultdict(lambda: [0, 0, ""])
        for nid, a in d.get("ascendancies", {}).items():
            row = t[a]
            row[0] += 1
            if p.get(nid) and p[nid][2]:
                row[1] += 1
            if p.get(nid) and "s" in p[nid][1]:
                row[2] = p[nid][2]
        return t
    ao, an = asc(o, po), asc(n, pn)
    out.append("")
    out.append("ascendancies: %d -> %d  (nodes, of them named; blank = no English name)" % (len(ao), len(an)))
    for a in sorted(set(ao) | set(an)):
        x, y = ao.get(a), an.get(a)
        tag = "ADDED" if x is None else ("REMOVED" if y is None else "")
        x = x or [0, 0, ""]
        y = y or [0, 0, ""]
        out.append("  %-12s %-22s nodes %3d -> %3d   named %3d -> %3d   blank %3d -> %3d %s" % (
            a, y[2] or x[2], x[0], y[0], x[1], y[1], x[0] - x[1], y[0] - y[1], tag))
    out.append("")
    return out


def view_endgame(o, n):
    out = ["#### Atlas and endgame"]
    for sec in ("objectives", "contents", "icons", "maps", "graphs"):
        a, b = o.get(sec, {}), n.get(sec, {})
        add = [k for k in b if k not in a]
        rem = [k for k in a if k not in b]
        chg = [k for k in a if k in b and a[k] != b[k]]
        out.append("%s: %d -> %d (added %d, removed %d, changed %d)" % (sec, len(a), len(b), len(add), len(rem), len(chg)))
        for k in add[:60]:
            out.append("  + %s: %s" % (k, short(b[k], 100)))
        for k in rem[:60]:
            out.append("  - %s: %s" % (k, short(a[k], 100)))
        for k in chg[:60]:
            out.append("  ~ %s: %s" % (k, brief(a[k], b[k])))
    ao, an = o.get("nodes", {}), n.get("nodes", {})
    per = collections.defaultdict(lambda: collections.Counter())
    for k, v in ao.items():
        per[v.get("graph", "?")]["old"] += 1
        if k not in an:
            per[v.get("graph", "?")]["removed"] += 1
        elif an[k] != v:
            per[v.get("graph", "?")]["changed"] += 1
            if set(an[k].get("links", [])) != set(v.get("links", [])):
                per[v.get("graph", "?")]["links changed"] += 1
            if (an[k].get("x"), an[k].get("y")) != (v.get("x"), v.get("y")):
                per[v.get("graph", "?")]["moved"] += 1
    for k, v in an.items():
        per[v.get("graph", "?")]["new"] += 1
        if k not in ao:
            per[v.get("graph", "?")]["added"] += 1
    out.append("")
    out.append("nodes by graph (Atlas tree = atlasskillgraph):")
    for g, c in sorted(per.items()):
        out.append("  %-34s %4d -> %4d  added %d, removed %d, changed %d (links %d, moved %d)" % (
            g, c["old"], c["new"], c["added"], c["removed"], c["changed"], c["links changed"], c["moved"]))
    for g in sorted(per):
        add = ["%s [%s] %s" % (k, v.get("flags", ""), ",".join(v.get("maps", []))) for k, v in an.items()
               if k not in ao and v.get("graph") == g]
        rem = ["%s [%s]" % (k, v.get("flags", "")) for k, v in ao.items() if k not in an and v.get("graph") == g]
        if add:
            listed(out, "  %s nodes added" % g, add, 100)
        if rem:
            listed(out, "  %s nodes removed" % g, rem, 100)
    to, tn = dget(o, "text", "en"), dget(n, "text", "en")
    out.append("")
    out.append("English texts: %d -> %d; areas named in `maps`/text:" % (len(to), len(tn)))
    listed(out, "  area texts added", ["%s = %s" % (k, tn[k]) for k in tn if k not in to and k.startswith("area/")], 100)
    listed(out, "  area texts removed", ["%s = %s" % (k, to[k]) for k in to if k not in tn and k.startswith("area/")], 100)
    out.append("")
    return out


def view_gems(o, n):
    out = ["#### Gems and skills"]
    go, gn = o.get("gems", {}), n.get("gems", {})
    no, nn = dget(o, "names", "en"), dget(n, "names", "en")
    out.append("gems: %d -> %d" % (len(go), len(gn)))
    for label, a, b, nm in (("added", gn, go, nn), ("removed", go, gn, no)):
        by = collections.defaultdict(list)
        for p, v in a.items():
            if p not in b:
                by[v.get("kind", "?")].append("%s  (%s)" % (nm.get(p, "(no name)"), p.rsplit("/", 1)[-1]))
        for kind, items in sorted(by.items()):
            listed(out, "%s %s" % (label, kind), sorted(items))
    ren = ["%s: %r -> %r" % (p.rsplit("/", 1)[-1], no.get(p), nn.get(p)) for p in go if p in gn and no.get(p) != nn.get(p)]
    listed(out, "gems renamed", ren)
    chg = ["%s: %s" % (nn.get(p) or p.rsplit("/", 1)[-1], brief(go[p], gn[p])) for p in go if p in gn and go[p] != gn[p]]
    listed(out, "gems with other fields changed (tags, attributes, effects)", chg)
    so, sn = dget(o, "skills", "en"), dget(n, "skills", "en")
    listed(out, "skills (ids -> English name) added", ["%s = %s" % (k, sn[k]) for k in sn if k not in so])
    listed(out, "skills removed", ["%s = %s" % (k, so[k]) for k in so if k not in sn])
    listed(out, "skills renamed", ["%s: %r -> %r" % (k, so[k], sn[k]) for k in so if k in sn and so[k] != sn[k]])
    out.append("")
    return out


def view_monster_names(o, n):
    out = ["#### Monster names (English)"]
    a, b = dget(o, "en"), dget(n, "en")
    listed(out, "added", ["%s = %s" % (k, b[k]) for k in b if k not in a])
    listed(out, "removed", ["%s = %s" % (k, a[k]) for k in a if k not in b])
    listed(out, "renamed", ["%s: %r -> %r" % (k, a[k], b[k]) for k in a if k in b and a[k] != b[k]])
    out.append("")
    return out


def view_spectres(o, n):
    out = ["#### Monsters (spectres table: every monster file)"]
    a, b = o.get("spectres", {}), n.get("spectres", {})

    def group(p):
        parts = p.split("/")
        return parts[2] if len(parts) > 3 else "(other)"
    for label, x, y in (("added", b, a), ("removed", a, b)):
        by = collections.defaultdict(list)
        for p in x:
            if p not in y:
                by[group(p)].append(p.split("Metadata/Monsters/", 1)[-1])
        out.append("monsters %s: %d, by folder: %s" % (label, sum(map(len, by.values())),
                   ", ".join("%s %d" % (k, len(v)) for k, v in sorted(by.items()))))
        for k, v in sorted(by.items()):
            listed(out, "  %s %s" % (label, k), sorted(v), 40)
    out.append("")
    return out


def view_boss(old_lines, new_lines):
    out = ["#### Boss mechanics"]
    verbs = collections.Counter()

    def verb(s):
        return s.split("|", 1)[0]
    so, sn = set(old_lines), set(new_lines)
    add, rem = sorted(sn - so), sorted(so - sn)
    for label, items in (("added", add), ("removed", rem)):
        c = collections.Counter(verb(s) for s in items)
        out.append("lines %s: %s" % (label, ", ".join("%s %d" % (k, v) for k, v in sorted(c.items())) or "none"))
    listed(out, "bosses added (boss|monster|name)", [s[5:] for s in add if s.startswith("boss|")], 150)
    listed(out, "bosses removed", [s[5:] for s in rem if s.startswith("boss|")], 150)
    listed(out, "other mechanics added (phase/enrage/seek/hide)", [s for s in add if not s.startswith("boss|")], 100)
    listed(out, "other mechanics removed", [s for s in rem if not s.startswith("boss|")], 100)
    out.append("")
    return out


def view_by_monster(title):
    def view(old_lines, new_lines):
        fo = {s.split("|", 1)[0] for s in old_lines}
        fn = {s.split("|", 1)[0] for s in new_lines}
        out = ["#### %s: entries by first field (monster or skill)" % title]
        listed(out, "added", sorted(fn - fo), 100)
        listed(out, "removed", sorted(fo - fn), 100)
        out.append("")
        return out
    return view


def area_group(k):
    m = re.match(r"^([^_]+_)", k)
    return m.group(1) if m else "(no prefix)"


def view_areas(o, n):
    out = ["#### Areas (English names by area Id)"]
    a, b = dget(o, "en"), dget(n, "en")
    out.append("areas: %d -> %d" % (len(a), len(b)))
    for label, x, y in (("added", b, a), ("removed", a, b)):
        by = collections.defaultdict(list)
        for k in x:
            if k not in y:
                by[area_group(k)].append("%s = %s" % (k, x[k]))
        out.append("%s by prefix: %s" % (label, ", ".join("%s %d" % (k, len(v)) for k, v in sorted(by.items())) or "none"))
        for k, v in sorted(by.items()):
            listed(out, "  %s %s" % (label, k), sorted(v), 120)
    listed(out, "renamed", ["%s: %r -> %r" % (k, a[k], b[k]) for k in a if k in b and a[k] != b[k]])
    out.append("")
    return out


def view_keys(title):
    """Keys added/removed per prefix for a dict keyed by area Id."""
    def view(o, n):
        out = ["#### %s: keys by area prefix" % title]
        for label, x, y in (("added", n, o), ("removed", o, n)):
            by = collections.defaultdict(list)
            for k in x:
                if k not in y:
                    by[area_group(k)].append(k)
            out.append("%s: %s" % (label, ", ".join("%s %d" % (k, len(v)) for k, v in sorted(by.items())) or "none"))
        out.append("")
        return out
    return view


def view_bases(o, n):
    out = ["#### Item bases (English names by class)"]
    a, b = o.get("bases", {}), n.get("bases", {})
    na, nb = dget(o, "names", "en"), dget(n, "names", "en")
    out.append("bases: %d -> %d" % (len(a), len(b)))
    for label, x, y, nm in (("added", b, a, nb), ("removed", a, b, na)):
        by = collections.defaultdict(list)
        for p, v in x.items():
            if p not in y:
                by[v.get("class", "?") if isinstance(v, dict) else "?"].append("%s  (%s)" % (nm.get(p, "(no name)"), p.rsplit("/", 1)[-1]))
        out.append("%s by class: %s" % (label, ", ".join("%s %d" % (k, len(v)) for k, v in sorted(by.items())) or "none"))
        for k, v in sorted(by.items()):
            listed(out, "  %s %s" % (label, k), sorted(v), 40)
    listed(out, "renamed", ["%s: %r -> %r" % (p.rsplit("/", 1)[-1], na.get(p), nb.get(p)) for p in a if p in b and na.get(p) != nb.get(p)])
    out.append("")
    return out


def view_item_names(o, n):
    out = ["#### Item names (English)"]
    a, b = dget(o, "en"), dget(n, "en")
    listed(out, "added", ["%s = %s" % (k, b[k]) for k in b if k not in a], 150)
    listed(out, "removed", ["%s = %s" % (k, a[k]) for k in a if k not in b], 150)
    listed(out, "renamed", ["%s: %r -> %r" % (k, a[k], b[k]) for k in a if k in b and a[k] != b[k]], 100)
    out.append("")
    return out


def view_ui(o, n):
    out = ["#### UI controls by screen"]
    co = collections.Counter(c.get("screen") for c in o.get("controls", []))
    cn = collections.Counter(c.get("screen") for c in n.get("controls", []))
    out.append("controls: %d -> %d; screens: %d -> %d" % (sum(co.values()), sum(cn.values()), len(co), len(cn)))
    listed(out, "screens added", ["%s (%d controls)" % (s, cn[s]) for s in sorted(cn, key=str) if s not in co], 150)
    listed(out, "screens removed", ["%s (%d controls)" % (s, co[s]) for s in sorted(co, key=str) if s not in cn], 150)
    ch = sorted(((abs(cn[s] - co[s]), s) for s in co if s in cn and cn[s] != co[s]), reverse=True)
    listed(out, "screens whose control count changed (largest first)",
           ["%s: %d -> %d" % (s, co[s], cn[s]) for _, s in ch], 60)
    out.append("")
    return out


JSON_VIEWS = {
    "passive-tree": view_passive, "endgame": view_endgame, "gems": view_gems, "monster-names": view_monster_names,
    "spectres": view_spectres, "area-names": view_areas, "item-bases": view_bases, "item-names": view_item_names,
    "ui-catalog": view_ui, "area-layouts": view_keys("area-layouts"), "map-hints": view_keys("map-hints"),
    "landmarks": view_keys("landmarks"),
}
TEXT_VIEWS = {
    "boss-mechanics": view_boss, "hit-times": view_by_monster("hit-times"), "attack-reach": view_by_monster("attack-reach"),
    "dodge-timings": view_by_monster("dodge-timings"), "telegraph-skills": view_by_monster("telegraph-skills"),
}


# ---------------------------------------------------------------- mod references

SKIP_DIRS = {"bin", "obj", ".git", "node_modules"}
UNESC = re.compile(r"\\(u[0-9a-fA-F]{4}|x[0-9a-fA-F]{1,4}|.)")
SIMPLE = {"n": "\n", "t": "\t", "r": "\r", "0": "\0", "\\": "\\", '"': '"', "'": "'"}


def unescape(s):
    if "\\" not in s:
        return s

    def sub(m):
        g = m.group(1)
        if g[0] in "ux" and len(g) > 1:
            return chr(int(g[1:], 16))
        return SIMPLE.get(g, g)
    return UNESC.sub(sub, s)


def code_literals(root_dirs):
    """{literal: [(file, line)]} of the string literals in the .cs files (not interpolated ones, not comments)."""
    lits = collections.defaultdict(list)
    lexer = re.compile(
        r'''//[^\n]*|/\*.*?\*/|"""(?:.|\n)*?"""|(?P<v>(?:\$@|@\$|@)"(?:[^"]|"")*")|(?P<r>\$?"(?:[^"\\\n]|\\.)*")|'(?:[^'\\\n]|\\.)+\'''',
        re.S)
    nfiles = 0
    for root in root_dirs:
        for dp, dns, fns in os.walk(root):
            dns[:] = [d for d in dns if d not in SKIP_DIRS]
            for fn in fns:
                if not fn.endswith(".cs"):
                    continue
                p = os.path.join(dp, fn)
                try:
                    text = open(p, encoding="utf-8-sig", errors="replace").read()
                except OSError:
                    continue
                nfiles += 1
                nl = [m.start() for m in re.finditer("\n", text)]
                for m in lexer.finditer(text):
                    v, r = m.group("v"), m.group("r")
                    if v is not None:
                        pre = v[: v.index('"')]
                        if "$" in pre:
                            continue
                        s = v[len(pre) + 1:-1].replace('""', '"')
                    elif r is not None:
                        if r.startswith("$"):
                            continue
                        s = unescape(r[1:-1])
                    else:
                        continue
                    if 3 <= len(s) <= 200 and s.strip():
                        lits[s].append((os.path.relpath(p, os.path.dirname(root_dirs[0])).replace("\\", "/"),
                                        bisect.bisect_left(nl, m.start()) + 1))
    return lits, nfiles


FIELD_SPLIT = re.compile(r"[\t|=;]")


def scan_json(obj, lits, hits, name):
    stack = [obj]
    while stack:
        x = stack.pop()
        if isinstance(x, dict):
            for k, v in x.items():
                if k in lits:
                    hits[k].add(name)
                if isinstance(v, str):
                    check(v, lits, hits, name)
                else:
                    stack.append(v)
        elif isinstance(x, list):
            for v in x:
                if isinstance(v, str):
                    check(v, lits, hits, name)
                else:
                    stack.append(v)


def check(s, lits, hits, name):
    if s in lits:
        hits[s].add(name)
    if "|" in s or "\t" in s or "=" in s or ";" in s:
        for part in FIELD_SPLIT.split(s):
            if part in lits:
                hits[part].add(name)


def scan_text(lines, lits, hits, name):
    for s in lines:
        check(s, lits, hits, name)
        for part in s.split(" "):
            if part in lits:
                hits[part].add(name)


# ---------------------------------------------------------------- main

def catalog_files(folder):
    out = {}
    for dp, dns, fns in os.walk(folder):
        for fn in fns:
            if fn.endswith(".json") or fn.endswith(".txt"):
                full = os.path.join(dp, fn)
                out[os.path.relpath(full, folder).replace("\\", "/")] = full
    return out


def main(argv):
    if len(argv) < 4:
        print(__doc__)
        return 2
    old_dir, new_dir, rep = argv[1], argv[2], argv[3]
    for d in (old_dir, new_dir):
        if not os.path.isdir(d):
            print("not a folder: " + d)
            return 2
    here = os.path.dirname(os.path.abspath(__file__))
    code_root = argv[4] if len(argv) > 4 else os.path.abspath(os.path.join(here, "..", "..", ".."))
    os.makedirs(rep, exist_ok=True)
    t0 = time.time()
    fo, fn_ = catalog_files(old_dir), catalog_files(new_dir)
    code_dirs = [d for d in (os.path.join(code_root, "Poe2Accessibility"), os.path.join(code_root, "host")) if os.path.isdir(d)]
    lits, ncode = code_literals(code_dirs) if code_dirs else ({}, 0)
    old_hits, new_hits = collections.defaultdict(set), collections.defaultdict(set)
    rows = []
    for name in sorted(set(fo) | set(fn_)):
        base = re.sub(r"\.(json|txt)$", "", name)
        repname = base.replace("/", "_") + ".txt"
        is_json = name.endswith(".json")
        if name not in fo or name not in fn_:
            if name in fn_:
                data = load(fn_[name], is_json)
                if lits:
                    scan(data, is_json, lits, new_hits, name)
            else:
                data = load(fo[name], is_json)
                if lits:
                    scan(data, is_json, lits, old_hits, name)
            rows.append((base, "added file" if name in fn_ else "FILE GONE", 0, 0, 0))
            continue
        o, n = load(fo[name], is_json), load(fn_[name], is_json)
        sink = Sink()
        views = []
        if is_json:
            diff(o, n, "", sink)
            if o != n and base in JSON_VIEWS:
                views = JSON_VIEWS[base](o, n)
        else:
            diff_text(o, n, sink)
            if o != n and base in TEXT_VIEWS:
                views = TEXT_VIEWS[base](o, n)
        if lits:
            scan(o, is_json, lits, old_hits, name)
            scan(n, is_json, lits, new_hits, name)
        c = sink.counts
        rows.append((base, "identical" if o == n else "", c["added"], c["removed"], c["changed"]))
        if o != n:
            lines = ["%s: +%d added, -%d removed, ~%d changed" % (base, c["added"], c["removed"], c["changed"]), ""]
            lines += views + ["#### Generic diff", ""] + sink.render()
            with open(os.path.join(rep, repname), "w", encoding="utf-8", newline="\n") as f:
                f.write("\n".join(lines) + "\n")
        del o, n
    # references
    broken = []
    if lits:
        for s, locs in lits.items():
            if s in old_hits and s not in new_hits:
                broken.append((s, locs))
    partial = [(s, lits[s], sorted(old_hits[s] - new_hits[s]), sorted(new_hits[s]))
               for s in old_hits if s in new_hits and old_hits[s] - new_hits[s]]
    write_refs(rep, broken, partial, len(lits), ncode, old_hits)
    with open(os.path.join(rep, "summary.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("Catalog diff: %s -> %s\n" % (old_dir, new_dir))
        f.write("%d catalogs compared in %.0f s; %d code literals checked in %d .cs files, %d the old catalogs hold that the new "
                "ones hold nowhere (mod-references.txt)\n\n" % (len(rows), time.time() - t0, len(lits), ncode, len(broken)))
        f.write("%-26s %9s %9s %9s  %s\n" % ("catalog", "added", "removed", "changed", ""))
        for base, note, a, r, c in rows:
            f.write("%-26s %9d %9d %9d  %s\n" % (base, a, r, c, note))
        gone = [b for b, note, *_ in rows if note == "FILE GONE"]
        new = [b for b, note, *_ in rows if note == "added file"]
        f.write("\nFiles added: %s\nFiles gone: %s\n" % (", ".join(new) or "none", ", ".join(gone) or "none"))
        f.write("Unchanged catalogs: %d\n" % sum(1 for r in rows if r[1] == "identical"))
    print(open(os.path.join(rep, "summary.txt"), encoding="utf-8").read())
    return 0


def load(path, is_json):
    if is_json:
        with open(path, encoding="utf-8-sig") as f:
            return json.load(f)
    return text_lines(path)


def scan(data, is_json, lits, hits, name):
    if is_json:
        scan_json(data, lits, hits, name)
    else:
        scan_text(data, lits, hits, name)


def write_refs(rep, broken, partial, nlits, ncode, old_hits):
    by_file = collections.defaultdict(list)
    for s, locs in broken:
        for f, ln in locs:
            by_file[f].append((ln, s))
    lines = ["Literals of the plugin's and host's code that the OLD catalogs hold and the NEW ones do not.",
             "%d literals checked (3-200 chars, from %d .cs files); %d are gone from every catalog; %d occurrences in %d files."
             % (nlits, ncode, len(broken), sum(len(v) for v in by_file.values()), len(by_file)),
             "A literal may also be a coincidence with a catalog word (check before fixing), but a removed Id or name is what breaks a rule.",
             "", "== by literal (with the old catalogs that held it)", ""]
    for s, locs in sorted(broken, key=lambda t: t[0]):
        lines.append("%s    [%s]" % (short(s, 120), ", ".join(sorted(old_hits[s]))))
        for f, ln in locs[:4]:
            lines.append("    %s:%d" % (f, ln))
        if len(locs) > 4:
            lines.append("    ... and %d more" % (len(locs) - 4))
    lines += ["", "== by source file", ""]
    for f in sorted(by_file):
        lines.append(f)
        for ln, s in sorted(by_file[f]):
            lines.append("  %d: %s" % (ln, short(s, 120)))
    lines += ["", "== still in some catalogs, gone from others (a rule that reads the catalog named first loses it; the literal "
              "may be a word, e.g. an area Id kept in other tables)", ""]
    for s, locs, lost, kept in sorted(partial, key=lambda t: t[0]):
        lines.append("%s    gone from [%s]; still in [%s]    e.g. %s:%d (%d uses)" % (
            short(s, 100), ", ".join(lost), ", ".join(kept[:6]), locs[0][0], locs[0][1], len(locs)))
    with open(os.path.join(rep, "mod-references.txt"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    sys.exit(main(sys.argv))

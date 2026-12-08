"""`.ui` files of two snapshots, compared by the name path of their elements (used by uinames.py ui-diff).

A `.ui` file is UTF-16LE text: `begin <Type> [based on <Base>]`, `id = name;`, properties ended by `;`, children
nested, `end`; `template <Type> ... end` declares a base. The element's name path is its ids from the root
(`confirmation_window/title_label`); a block with no id is `<Type>#n`, n counting siblings of that type. The same walk
as tools/Poe2UiExtract/UiScriptParser.cs, without the properties the mod does not read.
"""
import os, re, sys, collections, difflib

TOKEN = re.compile(r'"(?:[^"\\]|\\.)*"|//[^\n]*|[A-Za-z_$][\w$.\-]*|-?\d[\w.]*|[^\sA-Za-z_$0-9"]')


def read_ui(path):
    raw = open(path, "rb").read()
    if raw[:2] in (b"\xff\xfe", b"\xfe\xff"):
        return raw.decode("utf-16", "replace")
    if len(raw) > 1 and raw[1] == 0:
        return raw.decode("utf-16-le", "replace")
    return raw.decode("utf-8", "replace")


def parse(text):
    """{path: (type, base)} of every block, templates marked `template:` in the path."""
    toks = [t for t in TOKEN.findall(text) if not t.startswith("//")]
    out = {}
    stack = []            # [type, base, id, is_template, counters, path_cache]
    root_counts = collections.Counter()

    def path_of(i):
        parts = []
        for fr in stack[:i + 1]:
            parts.append(fr["id"] or f"{fr['type']}#{fr['n']}")
        return ("template:" if stack[0]["tpl"] else "") + "/".join(parts)

    pos, n = 0, len(toks)
    stmt = True
    while pos < n:
        t = toks[pos]
        if stmt and t in ("begin", "template"):
            tpl = t == "template"
            typ = toks[pos + 1] if pos + 1 < n else "?"
            base = None
            pos += 2
            if pos + 2 < n and toks[pos] == "based" and toks[pos + 1] == "on":
                base = toks[pos + 2]
                pos += 3
            counts = stack[-1]["counts"] if stack else root_counts
            counts[typ] += 1
            stack.append(dict(type=typ, base=base, id=None, tpl=tpl, n=counts[typ], counts=collections.Counter(), done=False))
            stmt = True
            continue
        if stmt and t == "end":
            if stack:
                fr = stack[-1]
                fr["done"] = True
                out[path_of(len(stack) - 1)] = (fr["type"], fr["base"])
                stack.pop()
            pos += 1
            continue
        if stmt and t == "<":
            while pos < n and toks[pos] != ">":
                pos += 1
            pos += 1
            continue
        if stmt and t in ("include", "const"):
            while pos < n and toks[pos] != ";" and not (t == "include" and toks[pos].startswith('"')):
                pos += 1
            pos += 1
            continue
        if stmt and stack and toks[pos] == "id" and pos + 2 < n and toks[pos + 1] == "=":
            stack[-1]["id"] = toks[pos + 2].strip('"')
        # skip the statement to its ';' (parentheses and braces nest, strings are one token)
        depth = 0
        while pos < n:
            c = toks[pos]
            pos += 1
            if c in "([{":
                depth += 1
            elif c in ")]}":
                depth -= 1
            elif c == ";" and depth <= 0:
                break
        stmt = True
    return out


def pair_renames(removed, added, old, new):
    """Pairs a removed path with an added one of the same parent and type (the names differ): by edit similarity."""
    by_parent = collections.defaultdict(list)
    for a in added:
        by_parent[(a.rsplit("/", 1)[0] if "/" in a else "", new[a][0])].append(a)
    pairs, used = [], set()
    for r in sorted(removed):
        key = (r.rsplit("/", 1)[0] if "/" in r else "", old[r][0])
        best, bs = None, 0.0
        for a in by_parent.get(key, []):
            if a in used:
                continue
            s = difflib.SequenceMatcher(None, r.rsplit("/", 1)[-1], a.rsplit("/", 1)[-1]).ratio()
            if s > bs:
                best, bs = a, s
        # a lone leftover of that type under that parent is a rename even when the spelling differs
        cnt_r = sum(1 for x in removed if (x.rsplit("/", 1)[0] if "/" in x else "", old[x][0]) == key)
        cnt_a = sum(1 for x in added if (x.rsplit("/", 1)[0] if "/" in x else "", new[x][0]) == key)
        if best and (bs >= 0.5 or (cnt_r == 1 and cnt_a == 1)):
            pairs.append((r, best, bs))
            used.add(best)
    return pairs


def label(folder):
    d = os.path.abspath(folder)
    return os.path.basename(os.path.dirname(d)) if os.path.basename(d) == "files" else os.path.basename(d)


def snapshot_files(folder):
    return {f: os.path.join(folder, f) for f in os.listdir(folder) if f.startswith("metadata_ui_") and f.endswith(".ui")}


def run(old_dir, new_dir, outdir):
    os.makedirs(outdir, exist_ok=True)
    a, b = snapshot_files(old_dir), snapshot_files(new_dir)
    lines = []
    P = lines.append
    P(f"# .ui files: {label(old_dir)} -> {label(new_dir)}")
    added_files = sorted(set(b) - set(a))
    removed_files = sorted(set(a) - set(b))
    same = changed = 0
    body = []
    totals = collections.Counter()
    for f in sorted(set(a) & set(b)):
        ta, tb = read_ui(a[f]), read_ui(b[f])
        if ta == tb:
            same += 1
            continue
        old, new = parse(ta), parse(tb)
        rem = {p for p in old if p not in new}
        add = {p for p in new if p not in old}
        ren = pair_renames(rem, add, old, new)
        for r, ad, _ in ren:
            rem.discard(r)
            add.discard(ad)
        retyped = [(p, old[p], new[p]) for p in old if p in new and old[p] != new[p]]
        # text changed with no element change (a property edit): counted, not listed
        changed += 1
        totals["added"] += len(add)
        totals["removed"] += len(rem)
        totals["renamed"] += len(ren)
        totals["retyped"] += len(retyped)
        chunk = [f"### {f}  (+{len(add)} -{len(rem)} renamed {len(ren)}" + (f", type changed {len(retyped)}" if retyped else "") + ")"]
        if not (add or rem or ren or retyped):
            chunk.append("- only properties changed (no element added, removed or renamed)")
        for p in sorted(add):
            chunk.append(f"- added {p}  [{new[p][0]}]")
        for p in sorted(rem):
            chunk.append(f"- removed {p}  [{old[p][0]}]")
        for r, ad, s in sorted(ren):
            chunk.append(f"- renamed {r} -> {ad}  [{old[r][0]}]")
        for p, o, nn in retyped:
            chunk.append(f"- type {p}: {o[0]}{' based on ' + o[1] if o[1] else ''} -> {nn[0]}{' based on ' + nn[1] if nn[1] else ''}")
        body.append(chunk)
    P(f"old {len(a)} files, new {len(b)}: {same} identical, {changed} changed, {len(added_files)} added, {len(removed_files)} removed")
    P(f"elements: +{totals['added']} -{totals['removed']} renamed {totals['renamed']}, type changed {totals['retyped']}")
    P("")
    if added_files:
        P("## Files added (new screens: their elements follow)")
        for f in added_files:
            els = parse(read_ui(b[f]))
            P(f"- {f}  {len(els)} elements: " + ", ".join(sorted(els)[:15]) + (" ..." if len(els) > 15 else ""))
        P("")
    if removed_files:
        P("## Files removed")
        for f in removed_files:
            P(f"- {f}")
        P("")
    P("## Files changed")
    for c in body:
        lines.extend(c)
    with open(os.path.join(outdir, "ui-report.md"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")
    print(f"{len(lines)} report lines -> {os.path.join(outdir, 'ui-report.md')}")

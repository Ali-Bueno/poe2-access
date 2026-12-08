"""Reads the UI names out of the game's exe, and says what a patch changed in them: file in, report out; nothing is run.

The UI is named by strings in .rdata: UTF-16LE snake_case layout names (`achivement_item_layout`), CamelCase ids
(`EShopDetailPage`), UTF-16LE paths (`Metadata/UI/...`, `Art/2DArt/UIImages/...`) and, as ASCII, the RTTI names of the UI's
classes (`.?AVBuildPlannerComboBox@InGame@Controls@UI@@`). For each name this keeps the section, its address and the
functions of .text that load its address with a RIP-relative LEA (the x-refs).

  extract <exe> [out.tsv]                      every name: kind, section, rva, functions that load it
  diff    <old exe> <new exe> <report folder> [--names <exe-names.txt>]
                                               names added and removed by family; the names the mod uses that went, each with
                                               the likeliest new names; new screens (clusters of added names)
  ui-diff <old snapshot> <new snapshot> <report folder>
                                               per .ui file, elements added, removed and renamed by their name path
                                               (snapshot = builds\\<id>\\files, see docs/patch-day.md section 1, step 5)
  skeleton <exe> <report folder>               per UI panel (a class's constructors and methods, or a function that loads a
                                               .ui file), its names in code order with the call each goes to (find child,
                                               name a control, load .ui, texture, text) and its sub-panels (uiskeleton.py)
  skeleton-diff <old exe> <new exe> <report folder>
                                               panels new, gone and changed (names added, removed, reordered; sub-panels)

Run: py -B -I tools/exe_reader/uinames.py <command> ...   (numpy; capstone for the skeletons; the exe is read as a file)
"""
import os, re, sys, bisect, collections, difflib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import PE, np

sys.stdout.reconfigure(encoding="utf-8", errors="replace")
HERE = os.path.dirname(os.path.abspath(__file__))
CATALOG = os.path.join(HERE, "..", "..", "Poe2Accessibility", "catalog", "exe-names.txt")

# ---------------------------------------------------------------- name rules
# Measured on 0.5.5 (26744644): 25,082 UTF-16 strings in .rdata, 2,662 snake_case, 8,327 CamelCase; the layout names
# the mod reads are all snake_case (or CamelCase for ids such as EShopDetailPage); paths and RTTI names are exact.
SNAKE = re.compile(r"^[a-z][a-z0-9]*(?:_[a-z0-9]+)+$")
CAMEL = re.compile(r"^[A-Z][A-Za-z0-9]*[a-z0-9][A-Z][A-Za-z0-9]*$")
WIDE = re.compile(rb"(?:[\x20-\x7e]\x00){4,}(?=\x00\x00)")
RTTI = re.compile(rb"\.\?A[VU][\x21-\x7e]{3,400}")
RTTI_UI = re.compile(r"([A-Za-z_]\w*)@((?:[A-Za-z_]\w*@)*)Controls@UI@@")
PATH_PREFIXES = ("Metadata/UI/", "Art/2DArt/", "Art/UI/", "Art/Textures/Interface")
DATA_SECTIONS = (".rdata", ".data", "_RDATA")
# Words that begin snake_case strings of the engine, not of the UI (the shader and particle parameters, mimalloc options).
UI_NAMESPACES = {"InGame", "PreGame", "Common", "Login", "Console"}
NOT_UI_PREFIX = {"emit", "http", "all", "no", "mi", "arena", "eager", "purge", "reset", "allow", "large", "reserve",
                 "deprecated", "abandoned", "texture", "shader", "light", "bone", "particle", "sound", "vertex",
                 "pixel", "fog", "shadow", "wind", "cloud", "water", "terrain", "decal", "camera"}


def rtti_ui_classes(data):
    """UI classes named by the RTTI strings of the .data section (type descriptors of lambdas and polymorphic classes):
    `...PopulateCombobox@BuildPlannerComboBox@InGame@Controls@UI@@...` gives UI::Controls::InGame::BuildPlannerComboBox.
    Most UI classes are not polymorphic, so only those named in some lambda or vtable show up."""
    found = set()
    for m in RTTI.finditer(data):
        for g in RTTI_UI.finditer(m.group()[4:].decode("ascii")):
            names = [x for x in (g.group(1) + "@" + g.group(2)).split("@") if x][::-1]   # outermost first
            if not names or names[0].startswith(("<", "?")) or names[0] == "Detail" or names[0].startswith("A6") or names == ["InGame"]:
                continue
            # the namespace (InGame, PreGame, ...) then the class; a method or lambda name after it is dropped
            take = names[:2] if len(names) >= 2 and names[0] in UI_NAMESPACES else names[:1]
            found.add("::".join(["UI", "Controls"] + take))
    return found


def classify(text):
    """The kind of a UTF-16 string, or None when it does not look like a UI name."""
    if "/" in text:
        if text.endswith(".ui") or text.startswith(PATH_PREFIXES):
            return "path"
        return None
    if " " in text or len(text) > 80:
        return None
    if SNAKE.match(text) and len(text) >= 5:
        return "layout"
    if CAMEL.match(text) and len(text) >= 6:
        return "id"
    return None


def family(name, kind):
    """The cluster a name belongs to: a path's folder, a snake_case name's first word, a CamelCase name's first hump."""
    if kind == "path":
        parts = name.split("/")
        if name.startswith("Art/2DArt/UIImages/"):
            return "/".join(parts[:5]) if len(parts) > 5 else "/".join(parts[:-1])
        return "/".join(parts[:-1]) or name
    if kind == "layout":
        return name.split("_")[0] + "_*"
    if kind == "class":
        return name.rsplit("::", 1)[0] + "::" + re.match(r"[A-Z][a-z0-9]*", name.rsplit("::", 1)[1]).group() + "*" \
            if re.match(r"[A-Z]", name.rsplit("::", 1)[1]) else name.rsplit("::", 1)[0] + "::"
    m = re.match(r"[A-Z][a-z0-9]*", name)
    return (m.group() if m else name) + "*"


class Names:
    """The names of one exe: self.items[(kind, name)] = dict(sec, rva, funcs)."""

    def __init__(self, path):
        self.path = path
        pe = PE(path)
        self.pe = pe
        img = pe.img
        self.items = {}
        self.order = []       # (rva, name) of every wide string kept or not: the neighbours of a name
        starts = {}           # string rva -> key
        for s in pe.sections:
            if s["name"] not in DATA_SECTIONS:
                continue
            lo, size = s["va"], s["vsize"]
            data = img[lo:lo + size]
            for m in WIDE.finditer(data):
                b, e = m.start(), m.end()
                # Literals sit on 8-byte boundaries: a stray 16-bit value before one (a length, a flag) reads as its first
                # letter ("sbuild_planner_blue"), so the start moves up to the boundary, at most three letters.
                while b % 8 and b < e - 8 and (b - m.start()) < 6:
                    b += 2
                if b % 8:
                    continue
                text = img[lo + b:lo + e].decode("utf-16le")
                rva = lo + b
                self.order.append((rva, text))
                kind = classify(text)
                if kind and (kind, text) not in self.items:
                    self.items[(kind, text)] = dict(sec=s["name"], rva=rva, funcs=set())
                    starts[rva] = (kind, text)
            for cls in rtti_ui_classes(data):
                if ("class", cls) not in self.items:
                    self.items[("class", cls)] = dict(sec=s["name"], rva=lo, funcs=set())
        self.order.sort()
        self._xrefs(starts)

    def _xrefs(self, starts):
        """Functions of .text with a RIP-relative LEA (48/4C 8D modrm disp32) onto a string kept."""
        pe = self.pe
        t = pe.sec(".text")
        a = pe.np[t["va"]:t["va"] + t["vsize"]]
        n = len(a) - 7
        hit = np.nonzero(((a[:n] & 0xFB) == 0x48) & (a[1:n + 1] == 0x8D) & ((a[2:n + 2] & 0xC7) == 0x05))[0]
        disp = (a[hit + 3].astype(np.int64) | a[hit + 4].astype(np.int64) << 8 | a[hit + 5].astype(np.int64) << 16
                | a[hit + 6].astype(np.int64) << 24)
        disp = np.where(disp >= 1 << 31, disp - (1 << 32), disp)
        target = hit + 7 + disp + t["va"]
        fb = pe.funcs()[:, 0].astype(np.int64)
        fe = pe.funcs()[:, 1].astype(np.int64)
        fidx = np.searchsorted(fb, hit + t["va"], side="right") - 1
        for tg, fi, at in zip(target.tolist(), fidx.tolist(), (hit + t["va"]).tolist()):
            key = starts.get(tg)
            if key is not None and fi >= 0 and at < fe[fi]:
                self.items[key]["funcs"].add(int(fb[fi]))
        self.func_names = collections.defaultdict(set)
        for key, it in self.items.items():
            for f in it["funcs"]:
                self.func_names[f].add(key)


# ---------------------------------------------------------------- the mod's names
def mod_names(path=None):
    """{name: (held in the catalog's exe, source file)} of the + and - lines of exe-names.txt."""
    out = {}
    with open(path or CATALOG, encoding="utf-8") as f:
        for line in f:
            if line.startswith("#") or not line.strip():
                continue
            p = line.rstrip("\n").split("\t")
            if len(p) >= 3:
                out[p[1]] = (p[0] == "+", p[2])
    return out


# ---------------------------------------------------------------- similarity
def tokens(name):
    return [t.lower() for t in re.findall(r"[A-Za-z][a-z0-9]*|[0-9]+", re.sub(r"[/_]", " ", name)) if t]


def similarity(old, new, shared_funcs=0, shared_neigh=0):
    """0..1: spelling (edit ratio), words in common, same function / same neighbours in the file."""
    sa = difflib.SequenceMatcher(None, old.lower(), new.lower()).ratio()
    ta, tb = set(tokens(old)), set(tokens(new))
    tok = len(ta & tb) / len(ta | tb) if ta | tb else 0
    fam = 0.1 if tokens(old)[:1] == tokens(new)[:1] else 0
    return 0.45 * sa + 0.3 * tok + fam + min(0.25, 0.1 * shared_funcs) + min(0.2, 0.1 * shared_neigh)


def proposals(gone_key, old, new, added, new_by_func, matched_old_funcs, new_neigh, old_neigh, top=3):
    kind, name = gone_key
    kept = {k for k in old.items if k in new.items}
    cands = collections.Counter()
    # strings loaded by the same function: the functions of the new exe that load the names that the old function loaded
    comp = set()
    for f in old.items[gone_key]["funcs"]:
        comp |= {k for k in old.func_names[f] if k in kept}
    cand_funcs = collections.Counter()
    for k in comp:
        for f in new.items[k]["funcs"]:
            cand_funcs[f] += 1
    best_funcs = {f for f, c in cand_funcs.items() if comp and c >= max(1, len(comp) // 2)}
    byfunc = collections.Counter()
    for f in best_funcs:
        for k in new.func_names[f]:
            if k in added and k[0] == kind:
                byfunc[k] += 1
    neigh = old_neigh.get(gone_key, set())
    out = []
    for k in added:
        if k[0] != kind:
            continue
        sh_f = byfunc.get(k, 0)
        sh_n = len(neigh & new_neigh.get(k, set()))
        s = similarity(name, k[1], sh_f, sh_n)
        out.append((s, k[1], sh_f, sh_n))
    out.sort(reverse=True)
    return out[:top]


def neighbours(names):
    """For each kept name, the two names before and after it in the file (any wide string): rename evidence."""
    pos = {}
    order = names.order
    idx = {t: i for i, (r, t) in enumerate(order)}
    res = {}
    for key in names.items:
        i = idx.get(key[1])
        if i is None:
            continue
        res[key] = {order[j][1] for j in range(max(0, i - 3), min(len(order), i + 4)) if j != i}
    return res


def noisy(key, names):
    """Layout names that are the engine's own (shader/particle parameters), judged by the first word and by never being
    loaded next to the UI."""
    kind, name = key
    return kind == "layout" and name.split("_")[0] in NOT_UI_PREFIX


# ---------------------------------------------------------------- diff
def cluster_new_screens(added, new, top_n=40):
    """Clusters of added names that look like one new panel: a shared prefix (4+ names) or one function that loads them."""
    groups = collections.defaultdict(list)
    for k in added:
        groups[(k[0], family(k[1], k[0]))].append(k)
    by_fam = {g: v for g, v in groups.items() if len(v) >= 4}
    # functions that load 3+ added names
    func_groups = collections.defaultdict(set)
    for k in added:
        for f in new.items[k]["funcs"]:
            func_groups[f].add(k)
    by_func = {f: v for f, v in func_groups.items() if len(v) >= 3}
    return by_fam, by_func


def label_of(cluster):
    toks = collections.Counter(t for _, n in cluster for t in tokens(n) if len(t) > 2)
    return " ".join(w for w, _ in toks.most_common(3))


def short(names, n=8):
    names = sorted(names)
    return ", ".join(names[:n]) + (f" ... (+{len(names) - n})" if len(names) > n else "")


def diff(old_exe, new_exe, outdir, catalog=None):
    os.makedirs(outdir, exist_ok=True)
    old, new = Names(old_exe), Names(new_exe)
    oldk, newk = set(old.items), set(new.items)
    added = sorted(k for k in newk - oldk if not noisy(k, new))
    removed = sorted(k for k in oldk - newk if not noisy(k, old))
    added_set = set(added)
    mod = mod_names(catalog)
    wide_new = {t for _, t in new.order}
    wide_old = {t for _, t in old.order}
    old_neigh, new_neigh = neighbours(old), neighbours(new)
    lines = []
    P = lines.append
    P(f"# UI names: {os.path.basename(os.path.dirname(old_exe))} -> {os.path.basename(os.path.dirname(new_exe))}")
    P(f"old {len(oldk)} names, new {len(newk)}; added {len(added)}, removed {len(removed)} "
      f"(engine-parameter names such as emit_*, mi_* left out)")
    P("")

    # ---- 1. the mod's names: every + name of exe-names.txt the new exe no longer holds as a string
    plus = {n: v for n, v in mod.items() if v[0]}
    gone = [(n, v[1]) for n, v in sorted(plus.items()) if n not in wide_new]
    P(f"## 1. Names the mod uses that changed: {len(gone)} of {len(plus)} + names gone")
    for name, src in gone:
        key = next((k for k in old.items if k[1] == name), None)
        P(f"- {name}  ({src})  GONE")
        if key is None:
            P("    the old exe does not hold it as a UI name by this tool's rules (a name of another family)")
            continue
        it = old.items[key]
        P(f"    was {it['sec']} rva {it['rva']:#x}, loaded by {len(it['funcs'])} function(s)")
        props = [x for x in proposals(key, old, new, added_set, None, None, new_neigh, old_neigh) if x[0] >= 0.35]
        for sc, cand, sf, sn in props:
            P(f"    -> {cand}   score {sc:.2f}  same-function {sf}  same-neighbours {sn}")
        if not props:
            P("    no likely successor among the added names: removed, or renamed out of the strings the tool reads")
    P("")

    # ---- 2. new screens
    by_fam, by_func = cluster_new_screens(added_set, new)
    P("## 2. New screens: clusters of added names")
    P("A cluster is 4+ added names with one prefix, or 3+ added names loaded by one function (its address in the new exe).")
    P("")
    P("### by prefix")
    for (kind, fam), v in sorted(by_fam.items(), key=lambda x: -len(x[1]))[:40]:
        P(f"- {fam} [{kind}] {len(v)}: " + short([n for _, n in v], 12))
    P("")
    P("### by function")
    for f, v in sorted(by_func.items(), key=lambda x: -len(x[1]))[:25]:
        P(f"- func {f:#x} [{label_of(v)}] {len(v)}: " + short([n for _, n in v], 12))
    P("")

    # ---- 3. removed names with a likely successor: renames, whether or not the mod uses the name
    P("## 3. Renames proposed for removed names (score 0.60 or more)")
    n_prop = 0
    for k in removed:
        if k[0] == "path":
            continue
        pr = proposals(k, old, new, added_set, None, None, new_neigh, old_neigh, top=1)
        if pr and pr[0][0] >= 0.60 and n_prop < 80:
            n_prop += 1
            P(f"- {k[1]} -> {pr[0][1]}   score {pr[0][0]:.2f}  same-function {pr[0][2]}  same-neighbours {pr[0][3]}")
    P("")

    # ---- 4. by family
    P("## 4. Added and removed by family")
    for title, keys in (("added", added), ("removed", removed)):
        fam = collections.defaultdict(list)
        for k in keys:
            fam[(k[0], family(k[1], k[0]))].append(k[1])
        P(f"### {title}: {len(keys)} names")
        singles = []
        shown = 0
        for (kind, f), v in sorted(fam.items(), key=lambda x: (-len(x[1]), x[0])):
            if len(v) >= 2 and shown >= 120:
                continue
            if len(v) >= 2:
                shown += 1
                P(f"- {f} [{kind}] {len(v)}: " + short(v, 5))
            else:
                singles.append(v[0])
        if singles:
            P(f"- single names ({len(singles)}): " + short(singles, 60))
        if shown >= 120:
            P(f"- (more families: the whole list is in {'added' if title == 'added' else 'removed'}.txt)")
        P("")
    with open(os.path.join(outdir, "report.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    for fn, keys, nm in (("added.txt", added, new), ("removed.txt", removed, old)):
        with open(os.path.join(outdir, fn), "w", encoding="utf-8") as f:
            for k in keys:
                f.write(f"{k[0]}\t{k[1]}\t{nm.items[k]['sec']}\t{nm.items[k]['rva']:#x}\t"
                        + ",".join(f"{x:#x}" for x in sorted(nm.items[k]['funcs'])) + "\n")
    print(f"{len(lines)} report lines; added {len(added)} removed {len(removed)}; mod names gone {len(gone)} -> {outdir}")


def main(argv):
    if len(argv) >= 3 and argv[1] == "extract":
        n = Names(argv[2])
        out = open(argv[3], "w", encoding="utf-8") if len(argv) > 3 else sys.stdout
        for (kind, name), it in sorted(n.items.items()):
            out.write(f"{kind}\t{name}\t{it['sec']}\t{it['rva']:#x}\t" + ",".join(f"{f:#x}" for f in sorted(it["funcs"])) + "\n")
    elif len(argv) in (5, 7) and argv[1] == "diff":
        diff(argv[2], argv[3], argv[4], argv[6] if len(argv) == 7 and argv[5] == "--names" else None)
    elif len(argv) == 4 and argv[1] == "skeleton":
        import uiskeleton
        uiskeleton.skeleton(argv[2], argv[3])
    elif len(argv) == 5 and argv[1] == "skeleton-diff":
        import uiskeleton
        uiskeleton.diff(argv[2], argv[3], argv[4])
    elif len(argv) == 5 and argv[1] == "ui-diff":
        import uidiff
        uidiff.run(argv[2], argv[3], argv[4])
    else:
        print(__doc__)
        return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))

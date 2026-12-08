"""Finds the code catalog's fields again in a new exe, from the old exe where their signatures hit; both read as files.

A line whose signatures do not all hit once and agree in the new exe is followed site by site: the old function holding
each signature is found in the new exe and the instruction aligned with the site is read (funcmatch.py). A value is
believed only when sites in two or more functions give it and no site gives another; then fresh signatures are made on
the new exe with signatures.py's rules and a catalog line is printed, ready to paste. The catalog is not edited.
How it decides and what it was measured to get right: docs/research/exe-layouts.md, "Re-anchoring after a patch".

Run: py -B -I tools/exe_reader/reanchor.py <old exe> <new exe> [--lost all|name,...] [--blind] [--catalog path] [--json path]
  --lost   treat these lines as lost in the new exe and keep their old signatures' bytes out of the matching (a test)
  --blind  with --lost, keep each site's whole old function out: it is found by strings, callers and callees only
Exit 0 when every line is unchanged or found again, 1 when any is left to a human.
"""
import argparse, collections, json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from signatures import Exe, CATALOG, operands
from funcmatch import Build, match, align

STRONG_MARGIN = 2       # instructions on each side of a site that must align exactly for the site to count as strong


def catalog(path):
    rows = []
    for row in open(path, encoding="utf-8"):
        cols = row.rstrip("\n").split("\t")
        if row.strip() and not row.startswith("#") and len(cols) >= 5:
            rows.append(dict(name=cols[0], target=cols[1], want=int(cols[2], 16), size=int(cols[3]), sigs=cols[4:]))
    return rows


def ins_at(build, a):
    """(function, index) of the instruction holding address a."""
    f = build.x.func_of(a)
    if not f:
        return None, None
    ins = build.func(f)[0]
    return f, next((k for k, x in enumerate(ins) if x.address <= a < x.address + x.size), None)


def old_sites(old, row):
    """The line's value in the old exe and the site of each signature that reads it there."""
    reads = [(sig, *old.x.read(sig, row["size"])) for sig in row["sigs"]]
    counts = collections.Counter(v for _, v, _ in reads if v is not None)
    if not counts:
        return None, []
    value = max(counts, key=lambda v: (counts[v], v == row["want"]))
    sites = []
    for sig, v, hit in reads:
        if v != value:
            continue
        toks = sig.split()
        at = hit + toks.index("^")
        f, s = ins_at(old, at)
        if s is not None:
            x = old.func(f)[0][s]
            sites.append(dict(sig=sig, hit=hit, span=(hit, hit + len(toks) - 1), f=f, s=s, off=at - x.address))
    return value, sites


def read_aligned(x, y, off, size):
    """(value, operand size, its byte in y) of y's operand in the place of x's at byte off, when y has one there."""
    for place_x, place_y in zip(operands(x), operands(y)):
        if place_x and place_x[0] == off and place_y:
            o, n = place_y
            return int.from_bytes(y.bytes[o:o + n], "little", signed=n > 1), n, o
    if x.size == y.size and x.mnemonic == y.mnemonic:
        return int.from_bytes(y.bytes[off:off + size], "little", signed=size > 1), size, off
    return None, size, off


def follow(old, new, site, size, avoid):
    """Where the old site went: value, new instruction and the evidence for it."""
    g, why, anchors = match(old, new, site["f"], site["s"], avoid)
    out = dict(old_func=site["f"][0], value=None, exact=False, evidence=why)
    if not g:
        return out
    a = align(old, new, site["f"], g, site["s"], anchors)
    if not a:
        out["evidence"] += f"; nothing in {g[0]:#x} aligns with the site"
        return out
    j, how, margin = a
    x, y = old.func(site["f"])[0][site["s"]], new.func(g)[0][j]
    value, width, at = read_aligned(x, y, site["off"], size)
    out.update(value=value, size=width, operand=at, new_func=g[0], new_ins=y.address,
               exact=how == "exact", strong=how == "exact" and margin >= STRONG_MARGIN,
               evidence=f"{site['f'][0]:#x} -> {g[0]:#x} ({why}); aligned {how}, {margin} each side: {y.mnemonic} {y.op_str}")
    return out


def by_signature(new, sig, size, old_func):
    value, hit = new.x.read(sig, size)
    if value is None:
        return None
    toks = sig.split()
    g, j = ins_at(new, hit + toks.index("^"))
    if j is None:
        return None
    y = new.func(g)[0][j]
    return dict(old_func=old_func, value=value, size=size, operand=hit + toks.index("^") - y.address, new_func=g[0],
                new_ins=y.address, exact=True, strong=True,
                evidence=f"its signature still hits once, at {hit:#x}")


def judge(results):
    """(value believed, None) when two or more functions on each side give it and no site gives another; else (None, why).
    A site aligned only by shape or by a replaced run is shown but not counted: in the tests those read other fields."""
    got = [r for r in results if r["value"] is not None and r["exact"]]
    values = {r["value"] for r in got}
    if len(values) != 1:
        return None, "the sites disagree" if values else "no site was found again"
    if len({r["old_func"] for r in results}) < 2:
        return None, "all its signatures are in one function: two are needed"
    if len({r["old_func"] for r in got}) < 2 or len({r["new_func"] for r in got}) < 2:
        return None, "only one function was found again"
    return values.pop(), None


def fresh_line(new, row, value, results):
    """A catalog line for the new exe: one fresh signature per new function that reads value, all of one operand size."""
    sigs, funcs, sizes = [], set(), collections.Counter(r["size"] for r in results if r["value"] == value and r["exact"])
    size = sizes.most_common(1)[0][0]
    for r in results:
        if r["value"] != value or not r["exact"] or r["size"] != size or r["new_func"] in funcs:
            continue
        found, _ = new.x.make(r["new_ins"], r["operand"])
        if found:
            sigs.append(found[0][2])
            funcs.add(r["new_func"])
    if len(sigs) < 2 or any(new.x.read(s, size)[0] != value for s in sigs):
        return None
    return "\t".join([row["name"], row["target"], f"{value:#x}", str(size)] + sigs)


def reanchor(old, new, row, lost, blind=False):
    """One catalog line's verdict in the new exe, with its evidence."""
    out = dict(name=row["name"], target=row["target"])
    value, sites = old_sites(old, row)
    out["old"] = value
    if not sites:
        return dict(out, status="not found", why="no signature hits once in the old exe")
    if not lost:
        reads = [new.x.read(sig, row["size"])[0] for sig in row["sigs"]]
        if None not in reads and len(set(reads)) == 1:
            return dict(out, new=reads[0], status="unchanged" if reads[0] == value else "moved")
    avoid = [s["f" if blind else "span"] for s in sites] if lost else []
    results = []
    for site in sites:
        r = None if lost else by_signature(new, site["sig"], row["size"], site["f"][0])
        results.append(r or follow(old, new, site, row["size"], avoid))
    out["sites"] = results
    believed, why = judge(results)
    if believed is None:
        return dict(out, status="not found", why=why + ", candidates:")
    line = fresh_line(new, row, believed, results)
    strong = sum(r.get("strong", False) for r in results if r["value"] == believed)
    if any(r["value"] not in (None, believed) for r in results):
        strong = 0      # a weakly aligned site read something else
    return dict(out, new=believed, status="found" if line else "found, no fresh signatures", line=line,
                confidence="high" if strong >= 2 else "medium")


def report(v):
    head = f"{v['name']} -> {v['target']}"
    old = f"{v['old']:#x}" if v["old"] is not None else "?"
    if v["status"] in ("unchanged", "moved"):
        print(f"{v['status']:<10} {head} {old}" + (f" -> {v['new']:#x}, read by its signatures" if v["status"] == "moved" else ""))
        return
    if v["status"].startswith("found"):
        print(f"{'found':<10} {head} {old} -> {v['new']:#x}, {v['confidence']} confidence")
    else:
        print(f"{'NOT FOUND':<10} {head} {old}: {v['why']}")
    for r in v.get("sites", []):
        value = f"{r['value']:#x}" if r["value"] is not None else "nothing"
        print(f"     {value:>8}  {r['evidence']}")
    if v.get("line"):
        print("     catalog line, tab-separated, to paste as it is:")
        print(v["line"])
    elif v["status"].startswith("found"):
        print("     no two fresh signatures from different functions could be made: make them by hand")


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("old"), ap.add_argument("new")
    ap.add_argument("--lost", default="")
    ap.add_argument("--blind", action="store_true")
    ap.add_argument("--catalog", default=CATALOG)
    ap.add_argument("--json")
    a = ap.parse_args()
    t0 = time.time()
    old, new = Build(Exe(a.old).index()), Build(Exe(a.new).index())
    lost = set(a.lost.split(",")) if a.lost else set()
    verdicts = []
    for row in catalog(a.catalog):
        v = reanchor(old, new, row, "all" in lost or row["name"] in lost, a.blind)
        report(v)
        verdicts.append(v)
    counts = collections.Counter(v["status"] for v in verdicts)
    print(f"{len(verdicts)} lines: " + ", ".join(f"{n} {s}" for s, n in counts.most_common()) + f" ({time.time() - t0:.0f} s)")
    if a.json:
        with open(a.json, "w", encoding="utf-8") as f:
            json.dump(verdicts, f, indent=1, default=str)
    return 0 if all(v["status"] in ("unchanged", "moved", "found") for v in verdicts) else 1


if __name__ == "__main__":
    sys.exit(main())

"""Which named graph nodes one edge type joins, per graph (one connected piece each).

    py -I edgejoin.py <dump> <area file prefix, e.g. act3_3_16> <edge regex> [entrance regex]
"""
import collections, glob, os, re, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'topology'))
from graphs import parse  # noqa: E402

dump, area, pat = sys.argv[1], sys.argv[2], re.compile(sys.argv[3], re.I)
for f in sorted(glob.glob(f'{dump}/t/metadata_terrain_gallows_{area}_graphs_*.?gr')):
    try:
        p = parse(f)
    except Exception:
        p = None
    if not p:
        continue
    size, nodes, edges = p
    named = {i: n[2] for i, n in enumerate(nodes) if n[2]}
    adj = collections.defaultdict(set)
    for u, v, et, _ in edges:
        if pat.search(et):
            adj[u].add(v); adj[v].add(u)
    seen, comps = set(), []
    for s in list(adj):
        if s in seen:
            continue
        st, c = [s], set()
        while st:
            x = st.pop()
            if x not in c:
                c.add(x); st += list(adj[x])
        seen |= c
        comps.append(sorted({named[x] for x in c if x in named}))
    print(os.path.basename(f).split('_graphs_')[1], 'pieces', [c for c in comps if c] or comps[:1], '| all', sorted(set(named.values())))

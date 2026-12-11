"""Compares the mod's passive tree catalog with GGG's own export of the tree.

The mod reads the tree from the game's files (`passive-tree` step: metadata/passiveskillgraph.psg and PassiveSkills); GGG
publishes the same tree as JSON (github.com/grindinggear/poe2-skilltree-export, data.json) around each patch. The two are
made independently, so where they agree the step read the patch right; where they differ, one of them is the patch's change
or the step's mistake. Also lists the multiple-choice nodes (an ascendancy node whose options the player picks).

    py -I tools/research/tree/compare_tree.py <GGG data.json> [<mod passive-tree.json>]

The mod's catalog defaults to Poe2Accessibility/catalog/passive-tree.json. Exit code 0 when nothing differs.
"""

import json
import sys
from pathlib import Path

EXAMPLES = 8
ROOT = "root"  # GGG's virtual node that links the class starts


def load(path):
    with open(path, encoding="utf-8") as file:
        return json.load(file)


def ggg_flags(node):
    flags = ""
    if node.get("isKeystone"):
        flags += "k"
    if node.get("isNotable"):
        flags += "n"
    if node.get("isJewelSocket"):
        flags += "j"
    if node.get("ascendancyId"):
        flags += "a"
    if node.get("isAscendancyStart"):
        flags += "s"
    return flags


def mod_flags(value):
    # "i" (icon only) has no GGG field; GGG's attribute and mastery kinds have no mod flag.
    return "".join(flag for flag in value.split("|", 1)[1] if flag in "knjas")


def report(title, items):
    items = sorted(items, key=str)
    if not items:
        return 0
    print(f"{title}: {len(items)}")
    for item in items[:EXAMPLES]:
        print(f"  {item}")
    return len(items)


def main(argv):
    if len(argv) not in (2, 3):
        print(__doc__)
        return 2
    ggg = load(argv[1])
    mod = load(argv[2] if len(argv) == 3 else Path(__file__).resolve().parents[3] / "Poe2Accessibility" / "catalog" / "passive-tree.json")
    gnodes = {key: node for key, node in ggg["nodes"].items() if key != ROOT}
    mnodes = mod["nodes"]
    names = mod["names"].get("en", {})
    shared = gnodes.keys() & mnodes.keys()
    print(f"GGG: {len(gnodes)} nodes; mod: {len(mnodes)} nodes; both: {len(shared)}")

    differences = 0
    differences += report("only in GGG's export (graph id, Id, name)", [(key, gnodes[key].get("id"), gnodes[key].get("name")) for key in gnodes.keys() - mnodes.keys()])
    differences += report("only in the mod's catalog (graph id, Id)", [(key, mnodes[key].split("|")[0]) for key in mnodes.keys() - gnodes.keys()])

    ids, kinds, wording, hidden = [], [], [], {}
    for key in shared:
        node = gnodes[key]
        passive = mnodes[key].split("|")[0]
        if not node.get("id") and not node.get("name"):
            # GGG blanks the nodes of what is not out yet (0.5.5: the Templar, Marauder, Duelist and Shadow ascendancies).
            owner = node.get("ascendancyId") or "main tree"
            hidden[owner] = hidden.get(owner, 0) + 1
            continue
        if node.get("id") and node["id"] != passive:
            ids.append((key, node["id"], passive))
        if ggg_flags(node) != mod_flags(mnodes[key]):
            kinds.append((key, passive, "GGG " + ggg_flags(node), "mod " + mod_flags(mnodes[key])))
        if node.get("name") and passive in names and node["name"].strip() != names[passive]:
            wording.append((key, passive, node["name"], names[passive]))
    if hidden:
        print(f"blank in GGG's export (not released), not compared: {', '.join(f'{owner} {count}' for owner, count in sorted(hidden.items()))}")
    differences += report("PassiveSkills Id differs (graph id, GGG, mod)", ids)
    differences += report("kind differs (k keystone, n notable, j jewel socket, a ascendancy, s its start)", kinds)
    differences += report("English name differs (graph id, Id, GGG, mod)", wording)

    glinks = {(min(a, b), max(a, b)) for key, node in gnodes.items() for other in node.get("out", []) + node.get("in", [])
              if other != ROOT and (a := int(key)) is not None and (b := int(other)) is not None}
    mlinks = {(min(int(key), other), max(int(key), other)) for key, others in mod["links"].items() for other in others}
    differences += report("links only in GGG's export", glinks - mlinks)
    differences += report("links only in the mod's catalog", mlinks - glinks)

    gstarts = {key for key, node in gnodes.items() if "classStartIndex" in node}
    differences += report("class starts differ (GGG only, mod only)", [("GGG", key) for key in gstarts - mod["starts"].keys()] + [("mod", key) for key in mod["starts"].keys() - gstarts])

    choices = {key: node for key, node in gnodes.items() if node.get("isMultipleChoice")}
    # From 1.0 a choice is one node whose effects are listed in it, not a parent with a node per option.
    variants = {key: node for key, node in gnodes.items() if node.get("isMultipleChoiceVariant")}
    print(f"multiple-choice nodes: {len(choices)} with a node per option, {len(variants)} with their effects listed")
    for key, node in sorted(variants.items(), key=lambda item: (item[1].get("ascendancyId") or "", item[1].get("name") or "")):
        print(f"  {key} {node.get('ascendancyId') or 'main tree'}: {node.get('name')} ({len(node.get('variantEffects', []))} effects)")
    for key, node in sorted(choices.items(), key=lambda item: (item[1].get("ascendancyId") or "", item[1].get("name") or "")):
        options = [option.get("name") for option in gnodes.values() if str(option.get("multipleChoiceParent")) == key]
        print(f"  {key} {node.get('ascendancyId') or 'main tree'}: {node.get('name')} -> {', '.join(options)}{'' if key in mnodes else ' (not in the mod catalog)'}")

    print("agree" if differences == 0 else f"{differences} differences")
    return 0 if differences == 0 else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))

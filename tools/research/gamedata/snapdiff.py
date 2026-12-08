"""What a patch changed in the game's files: two snapshots side by side.

A snapshot is a folder made by the bulk dumper (`dumper/`) before a patch overwrites the files: `sizes.tsv` (every bundled
path and its size, `LIST=2`) and `files/` (every non-media file, raw, `BIN=1`, named by its path in lower case with `/`
as `_`). Made for 26744644 (0.5.5, the last build before 1.0) under
D:\\code\\decompilers\\projects\\poe2-research\\builds\\<build id>\\; make the new one the same way (docs/patch-day.md).

    py -I tools/research/gamedata/snapdiff.py <old snapshot> <new snapshot> <report folder>

Writes to the report folder:
  summary.txt   counts by kind: files added, removed, resized (all bundled files) and changed (the dumped ones)
  paths.txt     every bundled path added or removed, by folder
  tables.txt    each .datc64 whose rows or row size changed (a row size change moves columns: the data steps' searches
                must find them again), and the tables added or removed
  strings/      per table, the rows added, removed or with other texts, each by its first text column (the Id) with
                its other texts. The rows added and removed are sound; "with other texts" is too in text tables
                (ClientStrings: Id and text), but in tables with number columns a number that happens to point at
                another row's text is read as one of its texts, so a "~" line there may only be a shifted number; a table whose layout cannot be read so gets the texts added and removed (Latin-script UTF-16 runs of the table's variable data, so each
                language's copy of a table, e.g. data/spanish/clientstrings.datc64, gets its own file); ClientStrings
                is the UI's text
  changed.txt   every dumped file whose bytes differ, by kind
"""

import collections
import os
import re
import struct
import sys

MARKER = b"\xbb" * 8  # a .datc64's variable data starts with it
# Runs of three or more UTF-16LE code units of Latin script (U+0009-U+02FF and the punctuation U+2000-U+20FF): a wider
# range reads the tables' numbers as CJK text. So the strings files cover the English and the Latin-script translations
# (Spanish, Portuguese, French, German, Turkish), not Russian, Thai, Japanese, Korean or Chinese.
TEXT = re.compile(rb"(?:[\x09\x0a\x20-\x7e\xa0-\xff]\x00|[\x00-\xff][\x01\x02\x20]){3,}")
MIN_LETTERS = 2


def sizes(snapshot):
    result = {}
    with open(os.path.join(snapshot, "sizes.tsv"), encoding="utf-8") as file:
        for line in file:
            path, _, size = line.rstrip("\n").rpartition("\t")
            result[path] = int(size)
    return result


def flat(path):
    return path.lower().replace("/", "_")


def kind(path):
    return os.path.splitext(path)[1].lower() or "(none)"


def table_shape(data):
    """Rows and row size of a .datc64, or None when it is not one."""
    if len(data) < 4:
        return None
    rows = struct.unpack_from("<I", data)[0]
    at = data.find(MARKER, 4)
    if at < 0 or rows == 0:
        return (rows, None) if at >= 0 else None
    fixed = at - 4
    return (rows, fixed // rows if fixed % rows == 0 else None)


def table_texts(data):
    at = data.find(MARKER, 4)
    if at < 0:
        return set()
    texts = set()
    for match in TEXT.finditer(data, at + len(MARKER)):
        raw = match.group()
        if len(raw) % 2:
            raw = raw[:-1]
        text = raw.decode("utf-16-le", "ignore").strip()
        if sum(char.isalpha() for char in text) >= MIN_LETTERS and text.isprintable():
            texts.add(text)
    return texts


STRING_SHARE = 0.9  # a column is text when this share of its non-zero values point at the start of a text


def string_at(data, start, base=None):
    """
    The UTF-16LE text a column's offset points at (it ends at a 32-bit zero), or None when there is none. With base (the
    variable data's start), the text must also begin one: right after the marker or after a 16-bit zero (another text's
    end, or a list of numbers, whose high bytes are zero), so a number that happens to point inside a text, where the
    unit before is a letter, is not taken for a text column. One letter is enough: area Ids are "G1_1".
    """
    if base is not None and start != base + len(MARKER) and (start < 2 or data[start - 2:start] != b"\0\0"):
        return None
    end = start
    while end + 4 <= len(data) and data[end:end + 4] != b"\0\0\0\0":
        end += 2
    if end + 4 > len(data):
        return None
    try:
        text = data[start:end].decode("utf-16-le")
    except UnicodeDecodeError:
        return None
    return text if text and all(char.isprintable() or char in "\r\n\t" for char in text) and any(char.isalpha() for char in text) else None


def table_rows(data):
    """Each row's texts, keyed by its first text column (a table's Id), or None when the table has no text column."""
    shape = table_shape(data)
    if not shape or not shape[1] or shape[0] == 0:
        return None
    rows, size = shape
    base = 4 + rows * size  # the variable data, which the columns' offsets count from
    columns = []
    for column in range(0, size - 7):
        if columns and column < columns[-1] + 8:
            continue  # inside the text column before: columns do not overlap
        values = [struct.unpack_from("<Q", data, 4 + row * size + column)[0] for row in range(0, rows, max(1, rows // 200))]
        values = [value for value in values if value]
        texts = [string_at(data, base + value, base) if value < len(data) - base else None for value in values]
        found = [text for text in texts if text]
        # Most texts of a real text column are longer than one letter: a number column that lands on text starts by chance
        # decodes as single letters ("M", "ɥ").
        if len(values) >= 3 and len(found) >= STRING_SHARE * len(values) and sum(1 for text in found if len(text) >= 2) >= STRING_SHARE * len(found):
            columns.append(column)
    if not columns:
        return None
    result = {}
    for row in range(rows):
        texts = []
        for column in columns:
            value = struct.unpack_from("<Q", data, 4 + row * size + column)[0]
            texts.append(string_at(data, base + value) if value and value < len(data) - base else None)
        key = texts[0] or f"#{row}"
        # One line each, and each text once: number columns that land on another row's text repeat it.
        result[key if key not in result else f"{key} #{row}"] = tuple(dict.fromkeys(" ".join(text.split()) for text in texts[1:] if text and text != key))
    return result


def read(snapshot, name):
    with open(os.path.join(snapshot, "files", name), "rb") as file:
        return file.read()


def main(argv):
    if len(argv) != 4:
        print(__doc__)
        return 2
    old_dir, new_dir, out = argv[1:]
    os.makedirs(os.path.join(out, "strings"), exist_ok=True)
    old, new = sizes(old_dir), sizes(new_dir)
    added, removed = new.keys() - old.keys(), old.keys() - new.keys()
    resized = {path for path in old.keys() & new.keys() if old[path] != new[path]}

    old_files = set(os.listdir(os.path.join(old_dir, "files")))
    new_files = set(os.listdir(os.path.join(new_dir, "files")))
    changed = sorted(name for name in old_files & new_files if read(old_dir, name) != read(new_dir, name))

    with open(os.path.join(out, "summary.txt"), "w", encoding="utf-8") as file:
        file.write(f"bundled files: {len(old)} before, {len(new)} after; {len(added)} added, {len(removed)} removed, {len(resized)} resized\n")
        file.write(f"dumped files: {len(old_files)} before, {len(new_files)} after; {len(changed)} changed\n\n")
        counts = collections.defaultdict(lambda: [0, 0, 0, 0])
        for path in added:
            counts[kind(path)][0] += 1
        for path in removed:
            counts[kind(path)][1] += 1
        for path in resized:
            counts[kind(path)][2] += 1
        for name in changed:
            counts[kind(name)][3] += 1
        file.write(f"{'kind':10} {'added':>8} {'removed':>8} {'resized':>8} {'changed':>8}\n")
        for ext, (a, r, s, c) in sorted(counts.items(), key=lambda item: -sum(item[1])):
            file.write(f"{ext:10} {a:8} {r:8} {s:8} {c:8}\n")

    with open(os.path.join(out, "paths.txt"), "w", encoding="utf-8") as file:
        for title, paths in (("added", added), ("removed", removed)):
            by_folder = collections.defaultdict(list)
            for path in paths:
                by_folder[path.rsplit("/", 1)[0] if "/" in path else ""].append(path.rsplit("/", 1)[-1])
            file.write(f"== {title}: {len(paths)}\n")
            for folder in sorted(by_folder):
                file.write(f"{folder}/ ({len(by_folder[folder])})\n")
                for name in sorted(by_folder[folder]):
                    file.write(f"  {name}\n")

    tables = sorted(name for name in old_files | new_files if name.endswith(".datc64"))
    with open(os.path.join(out, "tables.txt"), "w", encoding="utf-8") as file:
        file.write("table: rows before -> after, row size before -> after (a row size change moves columns)\n")
        for name in tables:
            if name not in new_files:
                file.write(f"REMOVED {name}\n")
                continue
            if name not in old_files:
                shape = table_shape(read(new_dir, name))
                file.write(f"ADDED {name}: {shape}\n")
                texts = table_texts(read(new_dir, name))
                if texts:
                    with open(os.path.join(out, "strings", name + ".txt"), "w", encoding="utf-8") as strings:
                        strings.write(f"== a new table: {len(texts)} texts\n" + "\n".join(f"+ {text}" for text in sorted(texts)) + "\n")
                continue
            if name not in changed:
                continue
            before, after = read(old_dir, name), read(new_dir, name)
            old_shape, new_shape = table_shape(before), table_shape(after)
            if old_shape != new_shape:
                flag = " ROW SIZE CHANGED" if old_shape and new_shape and old_shape[1] != new_shape[1] else ""
                file.write(f"{name}: {old_shape} -> {new_shape}{flag}\n")
            old_rows, new_rows = table_rows(before), table_rows(after)
            if old_rows is not None and new_rows is not None:
                plus = [key for key in new_rows if key not in old_rows]
                minus = [key for key in old_rows if key not in new_rows]
                edited = [key for key in new_rows if key in old_rows and new_rows[key] != old_rows[key]]
                if plus or minus or edited:
                    with open(os.path.join(out, "strings", name + ".txt"), "w", encoding="utf-8") as strings:
                        strings.write(f"== rows by their first text: {len(plus)} added, {len(minus)} removed, {len(edited)} with other texts\n")
                        strings.writelines(f"+ {key}: {' | '.join(new_rows[key])}\n" for key in plus)
                        strings.writelines(f"- {key}: {' | '.join(old_rows[key])}\n" for key in minus)
                        strings.writelines(f"~ {key}: {' | '.join(old_rows[key])}  ->  {' | '.join(new_rows[key])}\n" for key in edited)
                continue
            old_texts, new_texts = table_texts(before), table_texts(after)
            plus, minus = new_texts - old_texts, old_texts - new_texts
            if plus or minus:
                with open(os.path.join(out, "strings", name + ".txt"), "w", encoding="utf-8") as strings:
                    strings.write(f"== {len(plus)} added, {len(minus)} removed\n")
                    strings.writelines(f"+ {text}\n" for text in sorted(plus))
                    strings.writelines(f"- {text}\n" for text in sorted(minus))

    with open(os.path.join(out, "changed.txt"), "w", encoding="utf-8") as file:
        by_kind = collections.defaultdict(list)
        for name in changed:
            by_kind[kind(name)].append(name)
        for ext in sorted(by_kind, key=lambda e: -len(by_kind[e])):
            file.write(f"== {ext}: {len(by_kind[ext])}\n")
            file.writelines(f"  {name}\n" for name in by_kind[ext])

    print(open(os.path.join(out, "summary.txt"), encoding="utf-8").read())
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))

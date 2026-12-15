"""Read-only search for the game's stat lists (sorted (key, value) int32 pairs), for stat research (never writes; dev tool only).

  pairs <key> <value> [<key> <value> ...]  every list in the game's committed private memory that holds all the pairs given,
                                           printed from its start (the place of key 1, the level, when it is there)
  pointers <hex address>                   every 8-aligned place in that memory holding the address
  component <hex address> <level>          each pointer in the first 0x300 bytes of a Stats component whose target holds, at
                                           +0xF8, a std::vector of pairs starting with the level; with its size and the caps

Keys are Stats.dat rows plus one (catalog/game-ids.txt). The maximum resistances 139, 141, 143, 145 were found this way at 75
(docs/research/game-data-sources.md, "1.0 stats and the character panel").
"""
import argparse
import ctypes as C
import struct
import sys
from ctypes import wintypes as W

kernel32 = C.WinDLL('kernel32', use_last_error=True)
kernel32.OpenProcess.restype = W.HANDLE
kernel32.ReadProcessMemory.argtypes = [W.HANDLE, C.c_void_p, C.c_void_p, C.c_size_t, C.POINTER(C.c_size_t)]
kernel32.VirtualQueryEx.argtypes = [W.HANDLE, C.c_void_p, C.c_void_p, C.c_size_t]
kernel32.VirtualQueryEx.restype = C.c_size_t
PROCESS_QUERY_INFORMATION = 0x0400
PROCESS_VM_READ = 0x0010
MEM_COMMIT = 0x1000
MEM_PRIVATE = 0x20000
READABLE = {0x02, 0x04, 0x20, 0x40}  # read-only, read-write, execute-read, execute-read-write
MAX_REGION = 0x40000000
LIST_AT = 0xF8  # StatsStructInternal.Stats (host/GameOffsets/Objects/Components/Stats.cs)
COMPONENT_BYTES = 0x300
MAX_LIST_BYTES = 0x20000
LEVEL_KEY = 1
CAPS = (110, 139, 141, 143, 145, 176, 177, 178)  # maximum physical reduction, maximum resistances, max charges


class MemoryInfo(C.Structure):
    _fields_ = [('BaseAddress', C.c_void_p), ('AllocationBase', C.c_void_p), ('AllocationProtect', W.DWORD),
                ('PartitionId', W.WORD), ('RegionSize', C.c_size_t), ('State', W.DWORD), ('Protect', W.DWORD), ('Type', W.DWORD)]


class Process:
    def __init__(self, pid):
        self.handle = kernel32.OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, False, pid)
        if not self.handle:
            raise OSError(f'OpenProcess({pid}) failed: {C.get_last_error()}')

    def read(self, address, size):
        buffer = C.create_string_buffer(size)
        got = C.c_size_t()
        if not address or not kernel32.ReadProcessMemory(self.handle, C.c_void_p(address), buffer, size, C.byref(got)):
            return b''
        return buffer.raw[:got.value]

    def regions(self):
        """Each readable committed private region, as (base, bytes)."""
        address, info = 0, MemoryInfo()
        while kernel32.VirtualQueryEx(self.handle, C.c_void_p(address), C.byref(info), C.sizeof(info)):
            base, size = info.BaseAddress or 0, info.RegionSize
            if info.State == MEM_COMMIT and info.Type == MEM_PRIVATE and (info.Protect & 0xFF) in READABLE and size < MAX_REGION:
                data = self.read(base, size)
                if data:
                    yield base, data
            address = base + size


def pairs_from(data):
    return [struct.unpack_from('<ii', data, at) for at in range(0, len(data) - 7, 8)]


def find_lists(process, wanted):
    needles = [struct.pack('<ii', key, value) for key, value in wanted]
    for base, data in process.regions():
        at = data.find(needles[0])
        while at >= 0:
            if at % 4 == 0 and all(needle in data[max(0, at - 0x800):at + 0x800] for needle in needles[1:]):
                start = at
                while start >= 8 and 0 < struct.unpack_from('<i', data, start - 8)[0] < struct.unpack_from('<i', data, start)[0]:
                    start -= 8
                end = at
                while end + 16 <= len(data) and struct.unpack_from('<i', data, end)[0] < struct.unpack_from('<i', data, end + 8)[0]:
                    end += 8
                print(f'list at 0x{base + start:X}, {(end - start) // 8 + 1} sorted pairs: '
                      + ' '.join(f'({k},{v})' for k, v in pairs_from(data[start:end + 8])[:40]))
                at = end
            at = data.find(needles[0], at + 1)


def find_pointers(process, address):
    needle = struct.pack('<Q', address)
    for base, data in process.regions():
        at = data.find(needle)
        while at >= 0:
            if at % 8 == 0:
                print(f'0x{base + at:X}: ' + ' '.join(f'{value:016X}' for value in struct.unpack_from('<4Q', data, at)) if at + 32 <= len(data) else f'0x{base + at:X}')
            at = data.find(needle, at + 1)


def probe_component(process, component, level):
    block = process.read(component, COMPONENT_BYTES)
    for offset in range(0, len(block) - 7, 8):
        target = struct.unpack_from('<Q', block, offset)[0]
        vector = process.read(target, 24) and process.read(target + LIST_AT, 24)
        if len(vector) < 24:
            continue
        first, last, end = struct.unpack('<3Q', vector)
        size = last - first
        if not (0 < size <= MAX_LIST_BYTES and size % 8 == 0 and end >= last):
            continue
        held = dict(pairs_from(process.read(first, size)))
        if held.get(LEVEL_KEY) == level:
            print(f'+0x{offset:X} -> 0x{target:X}: {size // 8} pairs; caps ' + ' '.join(f'{key}={held.get(key)}' for key in CAPS))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--pid', type=int, required=True)
    sub = parser.add_subparsers(dest='action', required=True)
    pairs = sub.add_parser('pairs')
    pairs.add_argument('values', type=int, nargs='+')
    sub.add_parser('pointers').add_argument('address', type=lambda text: int(text, 16))
    component = sub.add_parser('component')
    component.add_argument('address', type=lambda text: int(text, 16))
    component.add_argument('level', type=int)
    args = parser.parse_args()
    process = Process(args.pid)
    if args.action == 'pairs':
        if len(args.values) % 2:
            parser.error('pairs takes keys and values two by two')
        find_lists(process, list(zip(args.values[::2], args.values[1::2])))
    elif args.action == 'pointers':
        find_pointers(process, args.address)
    else:
        probe_component(process, args.address, args.level)
    return 0


if __name__ == '__main__':
    sys.exit(main())

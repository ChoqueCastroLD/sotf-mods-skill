#!/usr/bin/env python3
"""Where did the game crash? Reads a Windows crash dump without a debugger.

usage: crashdump.py <file.dmp> [symbols.txt] [lines]

Prints the exception, the registers and, from the stack of the thread that crashed, everything that looks like a return
address, newest first. A name is the nearest one just below the address: from the dll's exports, and for GameAssembly.dll
also from symbols.txt (SharedBodies.Symbols(file) in scripts/live/SharedBodies.cs, made with the same build of the game).
Old values stay on a stack, so not every line was a call; look for the ones that make sense together. Only reads the files.

Dumps are in %LOCALAPPDATA%\\CrashDumps (SonsOfTheForest.exe.<process id>.dmp).

il2cpp_unity_liveness_... on the stack: Unity was throwing out what isn't used any more (on the way to the title screen,
or while a world loads) and met a reference to something that no longer exists. DeadRefs.cs in scripts/live names it.
"""
import bisect
import mmap
import os
import struct
import sys

REGISTERS = "rax rcx rdx rbx rsp rbp rsi rdi r8 r9 r10 r11 r12 r13 r14 r15 rip".split()


def exports(path):
    """(address, name) of everything a dll exports, sorted."""
    try:
        data = open(path, "rb").read()
    except OSError:
        return []
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    count, optional = struct.unpack_from("<H", data, pe + 6)[0], struct.unpack_from("<H", data, pe + 20)[0]
    table = struct.unpack_from("<I", data, pe + 24 + 112)[0]
    if not table:
        return []
    sections = [struct.unpack_from("<4I", data, pe + 24 + optional + 40 * i + 8) for i in range(count)]

    def at(rva):
        for size, start, raw, offset in sections:
            if start <= rva < start + max(size, raw):
                return rva - start + offset

    names, functions, name_at, number_at = struct.unpack_from("<4I", data, at(table) + 24)
    found = []
    for i in range(names):
        start = at(struct.unpack_from("<I", data, at(name_at) + 4 * i)[0])
        number = struct.unpack_from("<H", data, at(number_at) + 2 * i)[0]
        found.append((struct.unpack_from("<I", data, at(functions) + 4 * number)[0], data[start:data.index(b"\0", start)].decode("latin1")))
    return sorted(found)


def symbols(path):
    found = []
    for line in open(path, encoding="utf-8"):
        at, name = line.rstrip("\n").split("\t", 1)
        found.append((int(at, 16), name))
    return sorted(found)


class Dump:
    def __init__(self, path, table=None):
        self.file = open(path, "rb")
        self.data = mmap.mmap(self.file.fileno(), 0, access=mmap.ACCESS_READ)
        if self.data[:4] != b"MDMP":
            sys.exit("not a crash dump: " + path)
        count, at = struct.unpack_from("<II", self.data, 8)
        self.streams = {}
        for i in range(count):
            kind, size, offset = struct.unpack_from("<III", self.data, at + 12 * i)
            self.streams[kind] = offset
        self.table, self.names = table, {}
        self.modules, self.memory = self._modules(), self._memory()
        self.starts = [m[0] for m in self.memory]

    def _modules(self):
        at, found = self.streams[4], []
        for i in range(struct.unpack_from("<I", self.data, at)[0]):
            base, size, _, _, name = struct.unpack_from("<QIIII", self.data, at + 4 + 108 * i)
            length = struct.unpack_from("<I", self.data, name)[0]
            found.append((base, size, self.data[name + 4:name + 4 + length].decode("utf-16le")))
        return sorted(found)

    def _memory(self):
        found = []
        if 9 in self.streams:  # a full dump
            count, at = struct.unpack_from("<QQ", self.data, self.streams[9])
            for i in range(count):
                start, size = struct.unpack_from("<QQ", self.data, self.streams[9] + 16 + 16 * i)
                found.append((start, size, at))
                at += size
        if 5 in self.streams:
            for i in range(struct.unpack_from("<I", self.data, self.streams[5])[0]):
                found.append(struct.unpack_from("<QII", self.data, self.streams[5] + 4 + 16 * i))
        return sorted(found)

    def read(self, address, size):
        i = bisect.bisect_right(self.starts, address) - 1
        for start, length, at in self.memory[max(0, i - 3):i + 1][::-1]:
            if start <= address and address + size <= start + length:
                return self.data[at + address - start:at + address - start + size]

    def where(self, address):
        """dll+offset (nearest name), or None when it is no code."""
        i = bisect.bisect_right([m[0] for m in self.modules], address) - 1
        if i < 0 or address >= self.modules[i][0] + self.modules[i][1]:
            return None
        base, _, path = self.modules[i]
        name = path.replace("\\", "/").rsplit("/", 1)[-1]
        if path not in self.names:
            self.names[path] = sorted(exports(path) + (symbols(self.table) if self.table and name.lower() == "gameassembly.dll" else []))
        names, offset = self.names[path], address - base
        k = bisect.bisect_right(names, (offset, "\uffff")) - 1
        return f"{name}+0x{offset:X}" + (f"  {names[k][1]} +0x{offset - names[k][0]:X}" if k >= 0 and offset - names[k][0] < 0x2000 else "")


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    sys.stdout.reconfigure(encoding="utf-8")
    rest = sys.argv[2:]
    lines = next((int(a) for a in rest if a.isdigit()), 60)
    dump = Dump(sys.argv[1], next((a for a in rest if not a.isdigit()), None))
    at = dump.streams.get(6) or sys.exit("no exception in this dump")
    thread = struct.unpack_from("<I", dump.data, at)[0]
    code, _, _, address, count = struct.unpack_from("<IIQQI", dump.data, at + 8)
    values = struct.unpack_from("<15Q", dump.data, at + 40)[:min(count, 15)]
    print(f"thread {thread}: {code:X} at {dump.where(address) or hex(address)}")
    if code == 0xC0000005 and len(values) == 2:
        print(f"  {({0: 'reading', 1: 'writing', 8: 'running'}).get(values[0], '?')} 0x{values[1]:X}")
    context = struct.unpack_from("<II", dump.data, at + 160)[1]
    registers = dict(zip(REGISTERS, struct.unpack_from("<17Q", dump.data, context + 0x78)))
    for name, value in registers.items():
        print(f"  {name:3} {value:16X}  {dump.where(value) or ''}".rstrip())
    shown = 0
    for i in range(40000):
        word = dump.read(registers["rsp"] + 8 * i, 8)
        if word is None or shown >= lines:
            break
        found = dump.where(struct.unpack("<Q", word)[0])
        if found and not found.lower().startswith(("ntdll", "kernel")):
            print(f"  [rsp+{8 * i:X}] {found}")
            shown += 1


if __name__ == "__main__":
    main()

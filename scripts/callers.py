#!/usr/bin/env python3
"""Who calls this game method? Finds every direct call (call/jmp rel32) to a method in GameAssembly.dll.

usage: callers.py <GameAssembly.dll> <symbols.txt> <Method or Type.Method> [more...]

symbols.txt comes from SharedBodies.Symbols(file) (scripts/live/SharedBodies.cs), written once per game build; the
dedicated server is another build and needs its own. Only reads the files. Needs numpy.

No callers at all: the method is inlined, virtual, a delegate or a Unity message, so a Harmony patch may never fire.
"""
import bisect
import struct
import sys

import numpy as np


def main():
    if len(sys.argv) < 4:
        sys.exit(__doc__)
    dll, table, names = sys.argv[1], sys.argv[2], set(sys.argv[3:])
    symbols = {}
    for line in open(table, encoding="utf-8"):
        at, name = line.rstrip("\n").split("\t", 1)
        symbols.setdefault(int(at, 16), []).append(name)
    starts = sorted(symbols)
    wanted = {at for at, l in symbols.items() if any(("." + n.replace("::", ".")).endswith("." + w) for n in l for w in names)}
    if not wanted:
        sys.exit("no method of that name in " + table)

    data = open(dll, "rb").read()
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    sections = struct.unpack_from("<H", data, pe + 6)[0]
    optional = struct.unpack_from("<H", data, pe + 20)[0]
    found = {at: 0 for at in wanted}
    for i in range(sections):
        o = pe + 24 + optional + 40 * i
        name = data[o:o + 8].rstrip(b"\0").decode()
        if name not in (".text", "il2cpp"):
            continue
        _, address, size, offset = struct.unpack_from("<IIII", data, o + 8)
        code = np.frombuffer(data, np.uint8, size, offset)
        at = np.nonzero((code[:-5] == 0xE8) | (code[:-5] == 0xE9))[0]
        jump = sum(code[at + 1 + k].astype(np.int64) << (8 * k) for k in range(4))
        jump = np.where(jump >= 1 << 31, jump - (1 << 32), jump)
        target = address + at + 5 + jump
        for w in wanted:
            for p in at[target == w]:
                here = address + int(p)
                caller = starts[bisect.bisect_right(starts, here) - 1]
                found[w] += 1
                print(f"{symbols[w][0]}  <-  {symbols[caller][0]} +{here - caller:#x}")
    for w, n in found.items():
        if n == 0:
            print(f"{symbols[w][0]}: no direct callers")


main()

#!/usr/bin/env python3
"""Compare town snapshots as multisets. Repeated names and identical rows are legal."""
import argparse
import csv
from collections import Counter, defaultdict
from itertools import zip_longest

FIELDS = "place object mesh vertices indices bounds hash matrix materials enabled".split()


def read(path):
    groups = defaultdict(Counter)
    with open(path, encoding="utf-8-sig", newline="") as stream:
        rows = csv.reader(stream, strict=True)
        if next(rows, None) != FIELDS:
            raise ValueError(f"{path} has an unexpected header")
        for row in rows:
            if len(row) != len(FIELDS):
                raise ValueError(f"{path} line {rows.line_num} is incomplete")
            groups[tuple(row[:2])][tuple(row[2:])] += 1
    if not groups:
        raise ValueError(f"{path} contains no renderers")
    return groups


def compare(before, after):
    place = None
    for key in sorted(before.keys() | after.keys()):
        old, new = before[key], after[key]
        removed = sorted((old - new).elements())
        added = sorted((new - old).elements())
        for left, right in zip_longest(removed, added):
            if place != key[0]:
                place = key[0]
                print(f"[{place}]")
            if left is None:
                print("new", key[1], right)
            elif right is None:
                print("missing", key[1], left)
            else:
                changes = [f"{name} {a!r} -> {b!r}"
                           for name, a, b in zip(FIELDS[2:], left, right) if a != b]
                print("changed", key[1], " | ".join(changes))
    return int(place is not None)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before")
    parser.add_argument("after")
    args = parser.parse_args()
    try:
        raise SystemExit(compare(read(args.before), read(args.after)))
    except (OSError, ValueError, csv.Error) as error:
        parser.error(str(error))

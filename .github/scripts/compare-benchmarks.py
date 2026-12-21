"""Compares BenchmarkDotNet JSON reports of a base and a head build and prints a Markdown comment.

Usage: compare-benchmarks.py <base-dir> <head-dir>
Each directory holds one or more runs; every *-report-full-compressed.json below it is read.
Exits 1 when any benchmark allocates more bytes per operation on head than on base.
"""
import glob
import json
import os
import sys

MARKER = "<!-- chatter-benchmarks -->"
# Receiver bytes are process-wide and vary by about 1 B/op between runs. A real regression is at least one
# 8-byte word per operation, so a smaller increase is noise.
BYTES_TOLERANCE = 8
TIME_WARN = 0.15


def load(root):
    """Returns {benchmark: (best median ns, lowest bytes/op)} over every run under root."""
    results = {}
    for path in glob.glob(os.path.join(root, "**", "*-report-full-compressed.json"), recursive=True):
        with open(path) as f:
            for b in json.load(f)["Benchmarks"]:
                stats, memory = b.get("Statistics"), b.get("Memory")
                if not stats or not memory:
                    continue
                name = b["FullName"].removeprefix("Chatter.Benchmarks.")
                ns, bytes_ = stats["Median"], memory["BytesAllocatedPerOperation"]
                if name in results:
                    ns, bytes_ = min(ns, results[name][0]), min(bytes_, results[name][1])
                results[name] = (ns, bytes_)
    return results


def fmt_ns(ns):
    return f"{ns / 1000:,.2f} µs" if ns >= 1000 else f"{ns:,.1f} ns"


def compare(base, head):
    rows, regressions, slower = [], 0, 0
    for name in sorted(base.keys() | head.keys()):
        if name not in base or name not in head:
            rows.append(f"| {name} | {'missing on base' if name not in base else 'missing on head'} ||||||")
            continue
        (bns, bb), (hns, hb) = base[name], head[name]
        flags = []
        if hb - bb >= BYTES_TOLERANCE:
            regressions += 1
            flags.append("❌ bytes")
        dt = (hns - bns) / bns if bns else 0
        if dt > TIME_WARN:
            slower += 1
            flags.append("⚠️ time")
        rows.append(f"| {name} | {bb:,} | {hb:,} | {hb - bb:+,} | {fmt_ns(bns)} | {fmt_ns(hns)} | {dt:+.1%} | {' '.join(flags)} |")

    status = (f"❌ **{regressions} benchmark(s) allocate more per operation.**" if regressions
              else "✅ No allocation increase.")
    if slower:
        status += f" ⚠️ {slower} benchmark(s) look more than {TIME_WARN:.0%} slower (advisory)."
    lines = [
        MARKER,
        "### Benchmarks (JIT, base vs head)",
        "",
        status,
        "",
        "| Benchmark | Base B/op | Head B/op | Δ B | Base time | Head time | Δ time | |",
        "|---|--:|--:|--:|--:|--:|--:|---|",
        *rows,
        "",
        f"Bytes/op fail the check when they grow by {BYTES_TOLERANCE} B or more. Time is the best median over the runs"
        f" of a BenchmarkDotNet short job on a shared runner: it is advisory, flagged above +{TIME_WARN:.0%}, and never fails the check.",
    ]
    return "\n".join(lines), regressions


if __name__ == "__main__":
    markdown, regressions = compare(load(sys.argv[1]), load(sys.argv[2]))
    print(markdown)
    sys.exit(1 if regressions else 0)

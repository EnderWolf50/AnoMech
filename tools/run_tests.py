"""Run AnoMech.Tests split over several processes.

Usage: python tools/run_tests.py [--filter EXPR] [--seeds N] [--shards N] [--no-build]

The simulation lives in process-wide statics, so one process can only play one fight at a time.
Every shard plays each ScenarioCatalogTests strat on its part of the seeds; the other tests are
dealt out by how long they took last time, slow classes test by test. Exits non-zero on a failure, on a shard that
did not finish, and on a listed test no shard ran.

--filter takes a `dotnet test` filter; --seeds is the total per strat (default: test.runsettings).
$DALAMUD_HOME, when set, is where the build finds Dalamud."""

from __future__ import annotations
import argparse
import json
import os
import re
import shutil
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = ROOT / "tests" / "AnoMech.Tests"
DLL = PROJECT / "bin" / "Debug" / "net9.0-windows" / "AnoMech.Tests.dll"
SETTINGS = PROJECT / "test.runsettings"
OUT = PROJECT / "TestResults" / "shards"
DURATIONS = PROJECT / "TestResults" / "durations.json"
SEEDED = "AnoMech.Tests.ScenarioCatalogTests"
SPLIT_SECONDS = 5
TRX = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"


def build() -> None:
    command = ["dotnet", "build", str(PROJECT / "AnoMech.Tests.csproj"), "--nologo", "-v", "quiet", "-clp:ErrorsOnly"]
    if home := os.environ.get("DALAMUD_HOME"):
        command.append(f"-p:DalamudLibPath={home}/")
    if subprocess.run(command).returncode:
        sys.exit("build failed")


def list_tests() -> list[str]:
    target = OUT / "tests.txt"
    command = ["dotnet", "vstest", str(DLL), "--ListFullyQualifiedTests", f"--ListTestsTargetPath:{target}"]
    result = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if result.returncode or not target.exists():
        sys.exit(f"could not list the tests:\n{result.stdout}{result.stderr}")
    return [line for line in target.read_text(encoding="utf-8-sig").splitlines() if line]


def read_sources() -> tuple[set[str], set[str]]:
    """Class names, since a test's own name may contain dots, and the methods marked [Explicit]."""
    classes, explicit = set(), set()
    for path in PROJECT.rglob("*.cs"):
        if {"bin", "obj"} & set(path.relative_to(PROJECT).parts):
            continue
        text = path.read_text(encoding="utf-8-sig")
        if namespace := re.search(r"^namespace ([\w.]+)", text, re.M):
            classes |= {f"{namespace[1]}.{name}" for name in re.findall(r"\bclass (\w+)", text)}
        explicit |= set(re.findall(r"\[Explicit\b[^\n]*\n(?:\s*\[[^\n]*\n)*\s*public \w+ (\w+)\(", text))
    return classes, explicit


def by_class(tests: list[str], classes: set[str]) -> dict[str, list[str]]:
    owned: dict[str, list[str]] = {}
    for test in tests:
        parts = test.split("(")[0].split(".")
        owner = next((c for i in range(len(parts) - 1, 0, -1) if (c := ".".join(parts[:i])) in classes), None)
        if owner is None:
            sys.exit(f"no test class found for {test}")
        owned.setdefault(owner, []).append(test)
    return owned


def class_filter(name: str) -> str:
    return f"FullyQualifiedName~{name}."


def test_filter(name: str) -> str:
    return "FullyQualifiedName=" + re.sub(r"([\\()&|=!~])", r"\\\1", name)


def deal(owned: dict[str, list[str]], shards: int) -> list[list[str]]:
    """The filter terms each shard runs."""
    known = json.loads(DURATIONS.read_text(encoding="utf-8")) if DURATIONS.exists() else {}
    cost = {}
    for owner, tests in owned.items():
        if owner == SEEDED:
            continue
        each = {test: known.get(test, 0.05) for test in tests}
        # The command line has a length limit, so a class of very many tests stays whole.
        if sum(each.values()) > SPLIT_SECONDS and len(tests) <= 100:
            cost |= {test_filter(test): seconds for test, seconds in each.items()}
        else:
            cost[class_filter(owner)] = sum(each.values())
    load, hands = [0.0] * shards, [[] for _ in range(shards)]
    for term in sorted(cost, key=lambda t: (-cost[t], t)):
        i = load.index(min(load))
        load[i] += cost[term]
        hands[i].append(term)
    return hands


def write_settings(path: Path, seeds: int, shard: int) -> None:
    tree = ET.parse(SETTINGS)
    parameters = tree.getroot().find("TestRunParameters")
    parameters.find("Parameter[@name='SunnySeeds']").set("value", str(seeds))
    ET.SubElement(parameters, "Parameter", name="Shard", value=str(shard))
    tree.write(path, encoding="utf-8", xml_declaration=True)


def read_results(trx: Path):
    """(class, full name, outcome, seconds, message) of each test."""
    root = ET.parse(trx).getroot()
    owners = {unit.get("id"): unit.find(f"{TRX}TestMethod").get("className") for unit in root.iter(f"{TRX}UnitTest")}
    for result in root.iter(f"{TRX}UnitTestResult"):
        hours, minutes, seconds = (result.get("duration") or "0:0:0").split(":")
        owner = owners[result.get("testId")]
        message = result.findtext(f".//{TRX}Message") or ""
        yield (owner, result.get("testName"), result.get("outcome"),
               int(hours) * 3600 + int(minutes) * 60 + float(seconds), message)


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--filter")
    ap.add_argument("--seeds", type=int)
    ap.add_argument("--shards", type=int, default=max(1, (os.cpu_count() or 4) * 3 // 4))
    ap.add_argument("--no-build", action="store_true")
    args = ap.parse_args()
    seeds = args.seeds or int(ET.parse(SETTINGS).getroot().find(".//Parameter[@name='SunnySeeds']").get("value"))

    started = time.monotonic()
    if not args.no_build:
        build()
    shutil.rmtree(OUT, ignore_errors=True)
    OUT.mkdir(parents=True)
    classes, explicit = read_sources()
    # Never listed through --filter: listing matches fewer tests than a run does.
    listed = [test for test in list_tests() if test.split("(")[0].split(".")[-1] not in explicit]
    owned = by_class(listed, classes)

    running = []
    for i, hand in enumerate(deal(owned, args.shards)):
        share = seeds // args.shards + (i < seeds % args.shards)
        terms = hand + ([class_filter(SEEDED)] if share else [])
        if not terms:
            continue
        selection = "|".join(terms)
        if args.filter:
            selection = f"({args.filter})&({selection})"
        folder = OUT / str(i)
        folder.mkdir()
        write_settings(folder / "shard.runsettings", share, i)
        log = open(folder / "output.txt", "w", encoding="utf-8")
        running.append((i, folder, log, subprocess.Popen(
            ["dotnet", "test", str(DLL), "--settings", str(folder / "shard.runsettings"), "--filter", selection,
             "--results-directory", str(folder), "--logger", "trx;LogFileName=results.trx"],
            stdout=log, stderr=subprocess.STDOUT)))

    outcomes: dict[str, set[str]] = {}
    durations: Counter[str] = Counter()
    failures, broken = [], []
    for i, folder, log, process in running:
        code = process.wait()
        log.close()
        trx = folder / "results.trx"
        results = list(read_results(trx)) if trx.exists() else []
        failed = [r for r in results if r[2] == "Failed"]
        failures += [(i, r[1], r[4]) for r in failed]
        unmatched = args.filter and "No test matches" in (folder / "output.txt").read_text(encoding="utf-8", errors="replace")
        if not unmatched and (not results or (code and not failed)):
            broken.append(folder / "output.txt")
        for owner, name, outcome, duration, _ in results:
            outcomes.setdefault(f"{owner}.{name}", set()).add(outcome)
            durations[f"{owner}.{name}"] += duration

    for i, name, message in failures:
        print(f"FAILED {name} (shard {i})\n{message}\n")
    for path in broken:
        print(f"shard did not finish: {path}")
    if not outcomes and not broken:
        sys.exit("no test matches the filter")
    missing = set() if args.filter else set(listed) - outcomes.keys()
    for name in sorted(missing):
        print(f"did not run: {name}")
    failed = sum("Failed" in o for o in outcomes.values())
    skipped = sum(o == {"NotExecuted"} for o in outcomes.values())
    good = not (failed or broken or missing)
    if good and not args.filter:
        DURATIONS.write_text(json.dumps(durations, indent=1, ensure_ascii=False), encoding="utf-8")
    print(f"{'Passed' if good else 'FAILED'}: {len(outcomes) - failed - skipped} passed, {failed} failed, {skipped} skipped; "
          f"{seeds} seeds per strat, {len(running)} shards, {time.monotonic() - started:.0f}s")
    return 0 if good else 1


if __name__ == "__main__":
    sys.exit(main())

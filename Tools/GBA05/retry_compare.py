"""Compare non-overlapping, observed Retry cycles in GBA-05 Xiaomi sessions."""
import argparse
import json
from pathlib import Path
import re
from phone_report import summarize


def analyze(root):
    result = summarize(root)
    if not result["complete"]:
        raise ValueError("incomplete session")
    events = [json.loads(line) for line in (root/"session.jsonl").read_text().splitlines()]
    repeats = [event for event in events if event["event"] == "retry"]
    previous = 0
    slow = []
    for i, window in enumerate(repeats, 1):
        frames = window["frames"]
        if (window["cycle"] != i or frames[0] <= previous or
                frames[-1] - frames[0] < 1_000_000_000):
            raise ValueError(f"invalid capture for Retry {i}")
        previous = frames[-1]
        if any(b-a > 50_000_000 for a,b in zip(frames, frames[1:])):
            slow.append(i)
    result["slow_cycles"] = slow
    return result


def verify_resets(path, count):
    lines = path.read_text().splitlines()
    if len(lines) != count:
        raise ValueError("expected one grid reset per Retry")
    grids = set()
    for line in lines:
        match = re.fullmatch(r"GB_QA_RETRY grid=(-?\d+) mode=Rescue stage=4 sequence=0 score=0 shots=15 flame=[78] assisted=False", line)
        if not match:
            raise ValueError("unexpected attempt state")
        grids.add(match[1])
    if len(grids) != 1:
        raise ValueError("grid changed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    before, after = map(analyze, (args.before, args.after))
    verify_resets(args.after/"resets.txt", after["cycles"])
    for row in (before, after):
        print(row["cycles"], "cycles,", len(row["slow_cycles"]), "slow", row["frames"]["retry"])
    if not before["slow_cycles"] or after["slow_cycles"]:
        raise SystemExit("Retry frame regression unresolved")

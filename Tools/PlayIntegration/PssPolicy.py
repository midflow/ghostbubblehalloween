"""Gameplay only. Ad peaks are diagnostic, recovery is reviewed across cycles."""
import math

GAMEPLAY_MIB = 300


def within_budget(kib):
    if not isinstance(kib, (float, int)) or isinstance(kib, bool) or not math.isfinite(kib) or kib <= 0:
        raise ValueError('expected positive app PSS in KiB')
    return kib <= 1024 * GAMEPLAY_MIB

"""Owner-approved app PSS ceilings. Never round measurements before comparison."""
GAMEPLAY_MIB = 300
ADS_MIB = 350


def within_budget(kib, *, ads=False):
    if not isinstance(kib, (float, int)) or isinstance(kib, bool) or not kib > 0:
        raise ValueError('expected positive app PSS in KiB')
    return kib <= 1024 * (ADS_MIB if ads else GAMEPLAY_MIB)

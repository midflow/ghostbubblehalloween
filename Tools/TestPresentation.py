"""Negative controls based on a passing device capture. Never write to the capture."""
from pathlib import Path
import sys

from CheckPresentation import check


def mutations(trace):
    check(trace)
    rows = trace.splitlines()
    first = lambda key: next(i for i, row in enumerate(rows) if row.startswith(key))
    surge = first('GB_SURGE seq=2 ')
    roof = first('GB_ROOF ')
    landed = first('GB_FEED_LANDED ')
    result = first('GB_RESULT ')
    # Keep all the board hashes. Corrupt only the event timing or completion.
    for issue, src, dst in [('in flight', roof, surge), ('early result', result, max(i for i, row in enumerate(rows) if row.startswith('GB_FEED_LANDED '))),
                            ('late landing', landed, first('GB_AMMO seq=3 '))]:
        changed = rows.copy()
        changed.insert(dst, changed.pop(src))
        yield issue, changed
    changed = rows.copy()
    changed[surge] = changed[surge].replace('fallen=0', 'fallen=1')
    yield 'invalid detachment accounting', changed
    yield 'duplicate catch', rows[:surge]+['GB_CATCH cup=100 points=100 burst=100']+rows[surge:]
    yield 'missing landing', rows[:landed]+rows[landed+1:]


if __name__ == '__main__':
    for issue, changed in mutations(Path(sys.argv[1]).read_text()):
        try:
            check('\n'.join(changed))
        except ValueError as error:
            print(issue, 'rejected', error)
        else:
            raise AssertionError(issue)

"""Check the recorded device sequence, including feeds that end a run."""
from pathlib import Path
import re
import sys

from CheckPhysicsReplay import require
from CheckSurvivalFlood import verify


def check(text):
    summary = verify(text)
    require(text.rfind('GB_RESULT mode=Survival ') > text.rfind('GB_FEED_LANDED ') >= 0,
            'result obscures the final slide')
    flying = False
    catches = rows = slides = 0
    for event, body in re.findall(r'GB_(AMMO|SURGE|CATCH|ROOF|FEED_LANDED) (.*)', text):
        if event == 'AMMO':
            require(not flying and not rows, 'shot during feed')
            flying = True
        elif event == 'SURGE':
            require(flying, 'impact without shot')
            flying = False
            catches += int(re.search(r'fallen=(\d+)', body)[1])
        elif event == 'CATCH':
            require(catches > 0, 'unexpected cup')
            catches -= 1
        elif event == 'ROOF':
            require(not flying and not catches, 'roof inserted during shot or fall')
            rows += 1
        else:
            require(rows and body.strip() == 'rows='+str(rows), 'slide count')
            rows = 0
            slides += 1
    require(not flying and not rows and not catches and slides, 'unfinished visual sequence')
    return summary+' slides='+str(slides)


if __name__ == '__main__':
    print(check(Path(sys.argv[1]).read_text()))

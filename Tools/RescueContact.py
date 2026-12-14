"""Replay both historical -48 degree same-step Rainbow wall contacts on Rescue 12."""
from VerifyPractice import execute, require
from pathlib import Path
import sys

def run(root):
    fixture = Path('Tools/Campaign/RescueInputs').resolve()
    rows = (fixture/'042-2026.csv').read_text().splitlines()
    require(len(rows)==12 and rows[-1].endswith(',Win'),'Missing original Rescue route')
    out = root/'rainbow'
    out.mkdir()
    log = out/'pinned.log'
    require(execute(root/'host',log,'Rescue',[42],['-verifyWins','-winFolder',str(fixture)],2026)==0,'failed playback')
    events = log.with_suffix('.txt').read_text().splitlines()
    require([s.split()[-1] for s in events if s.startswith('WIN_STEP ')]==rows,'route changed')
    for turn,cell in [(6,407),(8,319)]:
        require(rows[turn-1].startswith('-48,0,1,') and
                f'CONTACT_PLAN level=42 turn={turn} cell={cell} banks=1 mask=1' in events,
                'late wall count missed')
    require('CAMPAIGN_SMOKE result=0' in events,'incomplete smoke')
    print('Rescue 12, seed 2026, 12 frozen shots including Rainbow turns 6 and 8 matched.')

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve())

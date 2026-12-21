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
    # Keep the 2026 regression on its original XML and web anchors in an isolated host.
    from ProbePractice import inject
    require(root.is_relative_to(Path('Builds').resolve()),'disposable host only')
    host=root/'host'
    data=host/'Assets/SweetHalloween/Scripts/Bubbles/LevelData.cs'
    rules=host/'Assets/SweetHalloween/Scripts/Specials/ChallengeRules.cs'
    originals={p:p.read_bytes() for p in (data,rules)}
    try:
        from LegacyAmmo import install
        source,old=install(host)
        originals[source]=old
        # This snapshot predates both the mode catalogue and descent. Keep its original
        # scroll curve. PracticeSeeds independently replays the current Rescue 12.
        inject(rules,'ChallengeMode.Rescue when Wave>=8 => 2,',
               'ChallengeMode.Rescue when Wave>=8 && Level!=42 => 2,')
        run=host/'Assets/SweetHalloween/Scripts/Specials/ChallengeRun.cs'
        originals[run]=run.read_bytes()
        inject(run,'if (ModeTactics.Enabled(Mode,Wave))','if (Level!=42 && ModeTactics.Enabled(Mode,Wave))')
        inject(data,'if (ChallengeRun.Active)','if (ChallengeRun.Active && currentLevel!=42)')
        inject(rules,'Stage = new StageRules($"{anchors[0]}:Web', 'Stage = Level==42 ? new StageRules("143:Web,407:Web,319:Web","RescueGhosts:3") : new StageRules($"{anchors[0]}:Web')
        require(execute(host,log,'Rescue',[42],['-verifyWins','-winFolder',str(fixture)],2026)==0,'failed playback')
    finally:
        for path,original in originals.items():
            path.write_bytes(original)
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

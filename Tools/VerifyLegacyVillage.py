"""Recheck old winning inputs with the pre-layout checkpoint default in an isolated Unity copy."""
from pathlib import Path
import sys
from CampaignJourney import prepare, inject, require
from VerifyPractice import execute
from VillageStudy import LEVELS

def verify(root):
    prepare(root)
    host = root/'host'
    inject(host/'Assets/SweetHalloween/Scripts/Bubbles/creatorBall.cs',
           'checkpoint?.layoutVersion ?? LevelData.CurrentLayoutVersion', '0')
    routes = Path('Tools/Campaign/LegacyVillage').resolve()
    log = root/'legacy.log'
    code = execute(host, log, 'None', LEVELS,
                   ['-campaignNoBoosts', '-verifyWins', '-winFolder', str(routes)])
    lines = log.read_text(errors='replace').splitlines()
    require(code == 0 and not any('Exception:' in x or x.startswith('WIN_PLAN ') for x in lines), 'legacy replay')
    runs = [line for line in lines if line.startswith('WIN_RUN ')]
    require(len(runs) == len(LEVELS), 'missing level')
    for level, line in zip(LEVELS, runs):
        require(line.startswith(f'WIN_RUN level={level} seed=1729 verify=True ') and line.endswith('result=Win'), line)
        actual = [x.split()[-1] for x in lines if x.startswith(f'WIN_STEP level={level} ')]
        require(actual == (routes/f'{level:03}-1729.csv').read_text().splitlines(), 'changed legacy route')
    (root/'results.txt').write_text('\n'.join(runs)+'\n')

if __name__ == '__main__':
    verify(Path(sys.argv[1]).resolve())

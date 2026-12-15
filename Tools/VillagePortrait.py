"""Run no-inventory searches with each phone viewport in isolated Unity copies."""
from pathlib import Path
import sys
from CampaignJourney import prepare, inject, require
from VerifyPractice import execute
from VillageStudy import LEVELS

def run(folder, height):
    root = folder/f'phone{height}'
    prepare(root)
    host = root/'host'
    viewport = host/'Assets/SweetHalloween/Scripts/GUI/PortraitViewport.cs'
    inject(viewport, 'var size = new Vector2Int(Screen.width, Screen.height);',
           f'var size = new Vector2Int(720,{height});')
    inject(viewport, 'Rect safeArea = Screen.safeArea;',
           f'Rect safeArea = new Rect(0,0,720,{height});')
    for seed in (1729, 139, 283):
        log = root/f'{seed}.log'
        code = execute(host, log, 'None', LEVELS, ['-campaignNoBoosts', '-seekWins'], seed)
        text = log.read_text(errors='replace')
        runs = [s for s in text.splitlines() if s.startswith('WIN_RUN ')]
        (root/f'results-{seed}.txt').write_text('\n'.join(runs)+'\n')
        require(len(runs) == len(LEVELS) and 'Exception:' not in text and code == 0, 'portrait run')
        for level, line in zip(LEVELS, runs):
            require(line.startswith(f'WIN_RUN level={level} seed={seed} ') and line.endswith('result=Win'), line)

if __name__ == '__main__':
    for height in (1280, 1600):
        run(Path(sys.argv[1]).resolve(), height)

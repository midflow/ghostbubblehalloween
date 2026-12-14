"""Replay frozen inputs under a repeating 30/120/60/20/120/60 Hz pattern."""
from pathlib import Path
import os, subprocess, sys
from CheckContacts import check, require

def run(root):
    root = root.resolve()
    if not root.is_relative_to(Path('Builds').resolve()):
        raise ValueError('Use a fresh Builds subdirectory')
    root.mkdir()
    for seed in (1729,42,2026):
        log = root/f'jitter-{seed}.log'
        with log.with_suffix('.stdout').open('w') as stream:
            result = subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(Path.cwd()),
                '-buildTarget','Android','-executeMethod','CampaignSmokeCheck.Run','-verifyWins','-auditContacts',
                '-campaignSeed',str(seed),'-variableCadence','-contactFps','60','-winLevels','41,32','-winFolder',
                'Tools/Campaign/CadenceInputs','-logFile',str(log)],stdout=stream,stderr=subprocess.STDOUT)
        log.with_suffix('.exit').write_text(str(result.returncode))
        result.check_returncode()
    verify(root)

def verify(root):
    for seed in (1729,42,2026):
        log = root/f'jitter-{seed}.log'
        shots = check(log,seed,60,verify=True)
        expected = []
        for level in (41,32):
            fixture = Path('Tools/Campaign/CadenceInputs')/f'{level:03}-{seed}.csv'
            expected.extend(f'WIN_STEP level={level} turn={i} {row}' for i,row in enumerate(fixture.read_text().splitlines(),1))
        require(shots == expected, 'Changed route')
        samples = [float(s.split('actual=')[1]) for s in log.read_text(errors='replace').splitlines() if s.startswith('PACING ')]
        for fps in (20,30,60,120):
            require(sum(abs(t-1/fps)<0.0001 for t in samples)>5, f'Missing {fps} Hz samples')
        print(f'Variable pacing seed={seed} frames={len(samples)} shots={len(shots)} wins=2')

if __name__ == '__main__':
    (verify if '--verify' in sys.argv else run)(Path(sys.argv[1]))

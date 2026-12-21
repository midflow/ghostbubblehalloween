"""Verify a mid-route mutation cannot hide behind an unchanged terminal total."""
from pathlib import Path
from tempfile import TemporaryDirectory
import re,shutil,sys
from CheckBalance import check
from CheckPhysicsReplay import require

def test(root):
    print(check(root))
    with TemporaryDirectory(dir='Builds') as tmp:
        base=Path(tmp)
        for folder in ('full','limited','holdout'):
            shutil.copytree(root/folder,base/folder)
        path=base/'full/1729-0-1.txt'
        original=path.read_text()
        marker=re.search(r'^SCORE_STEP level=100 turn=1 total=(\d+)$',original,re.M)
        require(marker,'first turn')
        for changed in (marker[0]+'0',marker[0].replace('turn=1','turn=2'),'',marker[0]+'\n'+marker[0]):
            path.write_text(original.replace(marker[0],changed,1))
            try: check(base)
            except ValueError: continue
            raise AssertionError('Accepted a corrupt intermediate score')
    print('Rejected altered total, turn substitution, missing and duplicate score events.')

if __name__=='__main__':
    test(Path(sys.argv[1]))

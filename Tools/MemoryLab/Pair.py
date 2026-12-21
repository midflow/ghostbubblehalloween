"""Reject confounded Android player pairs before reporting the build delta."""
from pathlib import Path
from statistics import median
import sys
from Compare import extract, memory


def pair(dev, rel):
    a, shots=extract(dev)
    b, other=extract(rel)
    if a['dev']!='True' or b['dev']!='False':
        raise ValueError('expected Development then Release')
    if shots!=other or a['render']!=b['render'] or a['api']!=b['api']:
        raise ValueError('board, surface or API mismatch')
    def values(path):
        return [memory(path/f'{n:02}.txt')['TOTAL PSS'] for n in range(6,12)]
    left,right=values(dev),values(rel)
    print(dev.name,rel.name,a['api'],a['render'],
          f'Dev={median(left):.2f} Release={median(right):.2f}',
          f'delta={median(left)-median(right):.2f}',
          f'Release_range={min(right):.2f}..{max(right):.2f}',
          f'Release_under250={sum(v < 250 for v in right)}/6')


if __name__=='__main__':
    pair(*map(Path,sys.argv[1:]))

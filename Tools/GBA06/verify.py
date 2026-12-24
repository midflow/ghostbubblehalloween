"""Check sanitized Guest Unity traces. Usage: python3 Tools/GBA06/verify.py LOG_DIRECTORY"""
from collections import Counter
from pathlib import Path
from statistics import median
import sys

root=Path(sys.argv[1])
def lines(name):
    return (root/(name+'.log')).read_text().splitlines()

def require(cond,detail):
    if not cond:
        raise ValueError(detail)

themes=['classic','halloween','lunar_new_year','original']
rows=lines('change')
require(len(rows)==30,'missing transitions')
for n,row in enumerate(rows):
    fields=row.split()
    require(fields[:3]==[str(n+1),'GB06_APPLY',themes[n%4]],row)
    require(fields[3]=='materials=14' and fields[4:6]==rows[n%4].split()[4:6],row)
pss=[int(row.split()[-1])/1024 for row in rows]
print(f'Home PSS MiB median {median(pss):.2f}, peak {max(pss):.2f}, delta {pss[-1]-pss[0]:.2f}')
for theme in themes:
    run=lines(theme)
    require(run[0]==f'GB06_BOARD {theme} 1729 6A43DE41',theme)
    require(run[1:]==lines('original')[1:],theme)
    require(len([x for x in run if x.startswith('GB06_SHOT ')])==4,theme)
    require(run[-1]=='GB06_SHOT 4 21 51237D0F 6700 Ready 0',theme)
print('Equivalent 4 shots, 4 themes, same catch sequence and coin snapshots')
fixture=lines('finalcups')
require(fixture[0]=='GB06_BOARD original 1729 2494F510' and len(fixture)==25,'fixture')
for speed in range(2):
    start=1+12*speed
    expected=Counter({f'GB06_CATCH {n} {points}':3 if n==2 else 2 for n,points in enumerate([100,500,1000,500,100])})
    require(Counter(fixture[start:start+11])==expected,'cup feedback')
    require(fixture[start+11]==f'GB06_FIXTURE speed={speed} scoreBefore=0 scoreAfter=0','extra credit')
print('11 columns x 2 speeds, no duplicate score from visual catches')

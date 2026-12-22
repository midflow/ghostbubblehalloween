"""Check Android anchors against the measured Gemini cavities, and against D1 physics."""
from gemini import RIMS, Path, json, sys, check
import review
from compare import trace

def verify(before,after):
    review.main(after,RIMS)
    pairs=sorted((before/'screens').glob('cup*.json'))
    check(len(pairs)==7,'missing D1 baseline')
    for p in pairs:
        old=json.loads(p.read_text())
        now=json.loads((after/'screens'/p.name).read_text())
        for k in ('cells','current','next','leftWall','rightWall','pixelsPerWorldUnit','danger','top','boosters','swap','safeArea','seed'):
            check(old[k]==now[k],(p.name,k))
        for a,b in zip(old['cups'],now['cups']):
            for k in ('pot','world','shape','collider','score','id'):
                check(a[k]==b[k],(p.name,k))
            if old['theme']=='original':check(a==b,'Original')
    for name in ['original',*RIMS]:
        rel='traces/r'+name+'_7_1729.log'
        check(trace(before/rel)==trace(after/rel),rel)
        check((after/'screens'/('cup'+name+'_720x1280.json')).is_file(),name)
    print('D1 parity: seven geometry captures, five shot traces, Original cup layouts')

if __name__=='__main__':verify(Path(sys.argv[1]),Path(sys.argv[2]))

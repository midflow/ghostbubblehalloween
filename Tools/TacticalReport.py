"""Check both first-pass policies. Winning proofs come from separate fresh Editor replays."""
from pathlib import Path
import sys,csv,io
from CheckPhysicsReplay import require

def report(root):
    output=io.StringIO()
    writer=csv.writer(output,lineterminator='\n')
    writer.writerow('policy mode stage seed turns result reason progress target'.split())
    for policy in ('full','limited','wrong'):
        for mode,count in [('Precision',30),('Rescue',30),('Boss',15)]:
            wrong=policy=='wrong'
            if wrong and mode!='Precision': continue
            for seed in (1729,42,2026):
                path=root/policy/f'{mode}-{seed}.txt'
                text=path.read_text().splitlines()
                def rows(lines,tag):
                    return [dict(v.split('=',1) for v in row.split()[1:]) for row in lines if row.startswith(tag+' ')]
                runs=rows(text,'PRACTICE')
                endings=rows(path.with_suffix('.events').read_text().splitlines(),'GB_END')
                stages=list(range(5 if wrong else 1,count+1,5 if wrong else 1))
                require([int(r['stage']) for r in runs]==stages and len(runs)==len(endings),path)
                result=int(any(r['result']=='Lose' for r in runs))
                require(path.with_suffix('.exit').read_text()==str(result) and
                        f'CAMPAIGN_SMOKE result={result}' in text and
                        not any(s.startswith('CONTACT_DRIFT') for s in text),path)
                for r,end in zip(runs,endings):
                    require(mode==r['mode']==end['mode'] and r['stage']==end['stage'] and
                            (r['result']=='Win')==(end['reason']=='clear'),r)
                    if wrong: require(r['sequence']=='1' and end['reason']=='bank',r)
                    writer.writerow([policy,mode,r['stage'],seed,r['sequence'],r['result'],end['reason'],r['progress'],r['target']])
    return output.getvalue()

if __name__=='__main__':
    Path(sys.argv[2]).write_text(report(Path(sys.argv[1])))

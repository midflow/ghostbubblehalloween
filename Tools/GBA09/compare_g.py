"""Compare Unity runs by (stage, seed, controller). Keep the raw per-shot input export private."""
import csv
import sys
from pathlib import Path
from statistics import median
from study import seeds
from Seals.catalog import regular, seals

def require(ok,msg):
    if not ok: raise ValueError(msg)

def read(path):
    with path.open() as f: return list(csv.DictReader(f))

def export(path,data):
    with path.open('w') as f:
        out=csv.DictWriter(f,fieldnames=list(data[0]),lineterminator='\n')
        out.writeheader()
        out.writerows(data)

def regular_runs(root):
    table={}
    for file in sorted((root/'logs').glob('*.csv')):
        rows=read(file)
        losses=any(x['result']=='Lose' for x in rows)
        require(file.with_suffix('.exit').read_text()==str(int(losses)),file)
        for row in rows:
            key=tuple(int(row[k]) for k in ('stage','seed','policy'))
            require(key not in table and row['result'] in ('Win','Lose'),key)
            turns=row['inputs'].split('|')
            require(len(turns)==int(row['shots']) and all(abs(int(t.split(',')[0]))<=60 for t in turns),key)
            table[key]=row
    require(set(table)=={(n,s,p) for n in regular for s in seeds for p in range(12)},'incomplete controller matrix')
    return table

def stats(cases):
    wins=[x for x in cases if x['result']=='Win']
    mid=lambda k:median(int(x[k]) for x in wins) if wins else ''
    return dict(games=len(cases),wins=len(wins),rate_pct=round(100*len(wins)/len(cases),2),
                median_shots=mid('shots'),median_left=mid('left'),
                wins_under_four=sum(int(x['shots'])<4 for x in wins))

def compare(before,after,old,new,out):
    out.mkdir(exist_ok=True)
    results=[]
    oldproof=read(old/'proof.csv')
    newproof=read(new/'proof.csv')
    for tag,folder,proof in [('F2',before,oldproof),('G',after,newproof)]:
        table=regular_runs(folder)
        export(out/(tag+'-inputs.csv'),[table[k] for k in sorted(table)])
        for stage in regular:
            for typ,controller in [('random',range(10)),('largest',[10]),('planner',[11])]:
                summary=stats([table[stage,seed,p] for seed in seeds for p in controller])
                results.append(dict(version=tag,stage=stage,policy=typ,**summary))
                if stage in (3,8) and tag=='G':
                    if typ=='random':require(summary['wins']<=60,stage)
                    if typ=='planner':require(summary['wins']==30 and summary['wins_under_four']==0,stage)
        for stage in seals:
            paths=[x for x in proof if int(x['stage'])==stage]
            require(len(paths)==(2 if tag=='G' and stage in (5,6,12,17) else 1),stage)
            require(all(int(r['paths'])==len(paths) for r in paths),stage)
    export(out/'policies.csv',results)
    comparison=[]
    for stage in range(1,19):
        line=dict(stage=stage)
        for tag,proof in [('F2',oldproof),('G',newproof)]:
            if stage in regular:
                for r in results:
                    if r['version']==tag and r['stage']==stage:
                        for k in ('wins','games','median_shots','median_left','wins_under_four'):
                            line[tag+'_'+r['policy']+'_'+k]=r[k]
                line[tag+'_paths']='not enumerated'
                line[tag+'_minimum']=''
            else:
                info=next(r for r in proof if int(r['stage'])==stage)
                line[tag+'_paths']=info['paths']
                line[tag+'_minimum']=info['minimum']
        comparison.append(line)
    export(out/'comparison.csv',comparison)
    print('7920 complete sessions; 18 paired stages')
if __name__=='__main__':
    compare(*map(Path,sys.argv[1:]))

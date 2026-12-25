"""Validate paired GBA-09G regular-stage studies and a separate Android-shaped sample."""
import csv
import sys
from pathlib import Path
from compare_g import require, read, export, stats
from study import seeds

def load(folder):
    rows=[]
    for p in sorted((folder/'logs').glob('*.csv')):
        batch=read(p)
        lost=int(any(r['result']=='Lose' for r in batch))
        require(p.with_suffix('.exit').read_text().strip()==str(lost),p)
        log=p.with_suffix('.log').read_text(errors='replace')
        require(f'CAMPAIGN_SMOKE result={lost}' in log and 'CONTACT_DRIFT' not in log,p)
        rows.extend(batch)
    return rows

def summarize(rows,version,stage,policies):
    subset=[r for r in rows if int(r['stage'])==stage]
    expected={(s,p) for s in seeds for p in policies}
    require(len(subset)==len(expected) and {(int(r['seed']),int(r['policy'])) for r in subset}==expected,version)
    for r in subset:
        steps=r['inputs'].split('|')
        require(r['result'] in ('Win','Lose') and len(steps)==int(r['shots'])==15-int(r['left']),r['seed'])
        for turn,s in enumerate(steps):
            cols=s.split(',')
            require(len(cols)==12 and -60<=int(cols[0])<=60 and int(cols[10])==14-turn,stage)
            require(not turn or steps[turn-1].split(',')[7]==cols[4],'broken board chain')
    won={int(r['seed']) for r in subset if r['result']=='Win' and int(r['policy']) in (10,11)}
    if version!='G':
        require(won==set(seeds),(version,stage,'no smart win',set(seeds)-won))
    for name,ps in [('random',range(10)),('largest',[10]),('planner',[11])]:
        cases=[r for r in subset if int(r['policy']) in ps]
        if not cases:continue
        summary=stats(cases)
        if version!='G':
            require(summary['wins_under_four']==0,(stage,name,'shortcut'))
            if name=='planner':
                require(summary['median_shots']>=5,(stage,'short median'))
        yield dict(version=version,stage=stage,policy=name,**summary)

def compare(baseline,current,phone7,phone13,output):
    held=read(baseline)
    batch=load(current)
    second=load(phone7)+load(phone13)
    require(len(batch)==720 and len(second)==120,'case count')
    result=[]
    for label,rows,policies in [('G',held,range(12)),('G2',batch,range(12)),('G2-720x1280',second,[10,11])]:
        for stage in (7,13):
            result.extend(summarize(rows,label,stage,policies))
    output.mkdir(exist_ok=True)
    export(output/'balance.csv',result)
    export(output/'inputs.csv',batch)
    export(output/'portrait-inputs.csv',second)
    print('720 paired trials + 120 Play Mode portrait trials, 2 boards x 30 seeds')
if __name__=='__main__':
    compare(*map(Path,sys.argv[1:]))

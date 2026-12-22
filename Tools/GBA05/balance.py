import csv,statistics
from pathlib import Path
rows=list(csv.DictReader(open('qa/campaign_150_matrix.csv')))
assert len(rows)==450 and {(int(r['level']),int(r['seed'])) for r in rows}=={(i,s) for i in range(1,151) for s in (42,1729,2026)}
with open('qa/campaign_balance_before_after.csv','w') as f:
 w=csv.writer(f,lineterminator="\n")
 w.writerow(['id','before','after','model_wins','casual_wins','median_moves_won','wins_under_3','action'])
 for i in range(1,151):
  a=[r for r in rows if int(r['level'])==i]
  assert len({r['budget'] for r in a})==1
  wins=[int(r['moves']) for r in a if r['model']=='MODEL_WIN']
  w.writerow([i,a[0]['budget'],a[0]['budget'],len(wins),sum(r['casual']=='MODEL_WIN' for r in a),statistics.median(wins) if wins else '',sum(v<=2 for v in wins),'review' if not wins or min(wins)<=2 else 'retain'])
for key in ['model','casual','first']:
 print(key,sum(r[key]=='MODEL_WIN' for r in rows))
print('missing',sorted(set(range(1,151))-{int(r['level']) for r in rows if r['model']=='MODEL_WIN'}))

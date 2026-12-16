"""Validate a private Play Console Android resource export without printing its values."""
import argparse
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

# Ordered exactly like Profile.RefreshAchievements, then PlayPublishing.Flush.
GROUPS={'clears':[1,5,10,25,50,99], 'stars':[3,15,30,75,150,250],
        'score':[500,2000,5000,10000,15000,25000], 'perfect':[1,3,10,20,40,80],
        'daily':[1,3,7,14,30,60], 'companions':[2,3,4,5,6]}
UNLOCKS=[f'{key}_{n}' for key,values in GROUPS.items() for n in values]+['weekly_reward']
BOARDS=['campaign','orbit','rescue','boss','survival','precision']

def template():
    return {'achievements':{k:'achievement_'+k for k in UNLOCKS},
            'leaderboards':{k:'leaderboard_'+k for k in BOARDS}}

def validate(raw,mapping,package):
    if len(raw)>262144 or '<!DOCTYPE' in raw or '<!ENTITY' in raw:
        raise ValueError('unsupported resource document')
    root=ET.fromstring(raw)
    if root.tag!='resources':
        raise ValueError('expected Android resources')
    resources={}
    for entry in root.findall('string'):
        key=entry.get('name')
        if not key or key in resources or len(entry):
            raise ValueError('invalid or duplicate resource name')
        resources[key]=(entry.text or '').strip()
    if not package or resources.get('package_name')!=package:
        raise ValueError('package mismatch')
    if not re.fullmatch(r'[1-9][0-9]+',resources.get('app_id','')):
        raise ValueError('invalid Play games application number')
    ids=[]
    if not isinstance(mapping,dict) or set(mapping)!=set(template()):
        raise ValueError('unexpected mapping groups')
    for group,slots,prefix in [('achievements',UNLOCKS,'achievement_'),('leaderboards',BOARDS,'leaderboard_')]:
        table=mapping[group]
        if not isinstance(table,dict) or set(table)!=set(slots):
            raise ValueError('incomplete mapping for '+group)
        for slot in slots:
            name=table[slot]
            if not isinstance(name,str) or not name.startswith(prefix):
                raise ValueError('wrong resource type for '+slot)
            value=resources.get(name,'')
            if not re.fullmatch('[a-zA-Z0-9_-]+',value) or value in ids:
                raise ValueError('missing, invalid or reused ID for '+slot)
            ids.append(value)
    return ids

def unique(pairs):
    result={}
    for key,value in pairs:
        if key in result:
            raise ValueError('duplicate mapping key')
        result[key]=value
    return result

def export_private(path,ids):
    # Never overwrite a previous mapping or place Play identifiers in the project.
    import os
    path=path.resolve()
    if path.is_relative_to(Path(__file__).resolve().parents[2]):
        raise ValueError('choose a private output outside the repository')
    with os.fdopen(os.open(path,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),'w') as out:
        json.dump(dict(achievementIds=ids[:36],boardIds=ids[36:]),out,indent=2)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--xml',type=Path)
    parser.add_argument('--mapping',type=Path)
    parser.add_argument('--private-output',type=Path)
    parser.add_argument('--template',action='store_true')
    args=parser.parse_args()
    if args.template:
        print(json.dumps(template(),indent=2))
    elif not args.xml or not args.mapping:
        parser.error('supply --xml and --mapping or use --template')
    else:
        ids=validate(args.xml.read_text(encoding='utf-8-sig'),json.loads(args.mapping.read_text(),object_pairs_hook=unique),
                 'com.midflow.ghostbubblehalloween')
        if args.private_output:
            export_private(args.private_output,ids)
        print('Resource structure matches QA package, 36 achievement slots and 6 boards. Live Play untested.')

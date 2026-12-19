"""Rebuild EN/VI catalog and the Play Games bulk achievement import from runtime slot order."""
import argparse
import csv
import io
import json
from pathlib import Path
import zipfile

from CheckResources import UNLOCKS, BOARDS, GROUPS

DOCS = Path(__file__).resolve().parents[2]/'docs/relaunch'
GROUP_TEXT = {
    'clears': ('Village Explorer', 'Nhà thám hiểm', 'Clear {n} different campaign {levels}.', 'Vượt qua {n} màn chiến dịch khác nhau.', 'Completed'),
    'stars': ('Starlight', 'Ánh sao', 'Earn {n} campaign stars.', 'Thu thập {n} sao trong chiến dịch.', 'Stars'),
    'score': ('High Scorer', 'Cao thủ ghi điểm', 'Score {n} points in a single campaign level.', 'Đạt {n} điểm trong một màn chiến dịch.', 'bestScore'),
    'perfect': ('Triple Star', 'Ba sao', 'Earn three stars on {n} campaign {levels}.', 'Đạt ba sao ở {n} màn chiến dịch.', 'threeStarLevels'),
    'daily': ('Daily Hunter', 'Thợ săn mỗi ngày', 'Win {n} daily {challenges}.', 'Thắng {n} thử thách ngày.', 'challengeWins'),
    'companions': ('Ghost Friends', 'Bạn ma', 'Collect {n} companions.', 'Sở hữu {n} bạn đồng hành.', 'ownedCompanions'),
    'weekly': ('Weekly Treasure', 'Kho báu tuần', 'Earn a weekly reward.', 'Nhận phần thưởng tuần đầu tiên.', 'weeklyRewards'),
}
BOARD_TEXT = {
    'campaign': ('Campaign Champion', 'Nhà vô địch chiến dịch', 'Best campaign level score', 'bestScore'),
    'orbit': ('Ghost Orbit', 'Quỹ đạo ma', 'Best Rounded campaign score', 'records[Rounded]'),
    'rescue': ('Ghost Rescue', 'Giải cứu ma', 'Best Rescue stage score', 'max(Rescue)'),
    'boss': ('Boss Battle', 'Đấu trùm', 'Best Boss stage score', 'max(Boss)'),
    'survival': ('Survival', 'Sinh tồn', 'Best Survival score', 'survivalScore'),
    'precision': ('Precision Puzzle', 'Bắn chính xác', 'Best Precision stage score', 'max(Precision)'),
}

def table(rows):
    out = io.StringIO()
    csv.writer(out, lineterminator='\n').writerows(rows)
    return out.getvalue()

def catalog():
    achievements = [['internal_key','name_en','name_vi','description_en','description_vi','condition','type','steps','points','initial_state','icon','google_resource_id']]
    boards = [['internal_key','name_en','name_vi','description','source','format','ordering','min','max','google_resource_id']]
    metadata, localized = [], []
    mapping = {'achievements':{}, 'leaderboards':{}}
    for order, key in enumerate(UNLOCKS, 1):
        group, suffix = key.split('_')
        n = int(suffix) if group!='weekly' else 1
        en, vi, desc, trans, field = GROUP_TEXT[group]
        if group!='weekly':
            en += ' '+suffix
            vi += ' '+suffix
        desc = desc.format(n=n, levels='level' if n==1 else 'levels', challenges='challenge' if n==1 else 'challenges')
        trans = trans.format(n=n)
        points = 20 if group=='weekly' else 5*(1+GROUPS[group].index(n))
        achievements.append([key,en,vi,desc,trans,f'{field} >= {n}','Standard','',points,'Revealed','Console default',''])
        metadata.append([en,desc,'False','','Revealed',points,order])
        localized.append([en,vi,trans,'vi'])
        mapping['achievements'][key]='achievement_'+en.lower().replace(' ','_')
    for key in BOARDS:
        en, vi, desc, field = BOARD_TEXT[key]
        boards.append([key,en,vi,desc,field,'Numeric (0 decimals)','Larger is better','','',''])
        mapping['leaderboards'][key]='leaderboard_'+en.lower().replace(' ','_')
    sources = {'PGS_ACHIEVEMENTS.csv':table(achievements),'PGS_LEADERBOARDS.csv':table(boards),
               'PGS_RESOURCE_MAPPING.json':json.dumps(mapping,indent=2)+'\n'}
    return sources, {'AchievementsMetadata.csv':table(metadata),'AchievementsLocalizations.csv':table(localized)}

def export(path):
    sources, files = catalog()
    for name, body in sources.items():
        if (DOCS/name).read_text()!=body:
            raise ValueError('catalog drift in '+name)
    with zipfile.ZipFile(path,'x',zipfile.ZIP_DEFLATED) as out:
        for name, body in files.items():
            out.writestr(name,body)
    with zipfile.ZipFile(path) as check:
        if check.testzip() or {name:check.read(name).decode() for name in check.namelist()}!=files:
            raise ValueError('import archive verification failed')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--refresh',action='store_true')
    parser.add_argument('--import-zip',type=Path)
    args=parser.parse_args()
    if args.refresh:
        for name,body in catalog()[0].items():
            (DOCS/name).write_text(body)
    if args.import_zip:
        export(args.import_zip)

"""Offline consistency gate. No publishing, account calls, or price fallback."""
import json
from pathlib import Path
from Seals.catalog import regular,seals

def check():
    root=Path(__file__).resolve().parents[2]
    data=json.loads((root/'docs/GBA09_PLAY_DRAFT.json').read_text())
    code=root/'Assets/SweetHalloween/Scripts'
    event=(code/'Specials/TetEvent.cs').read_text()
    world=(code/'Progression/SeasonWorld.cs').read_text()
    billing=(root/'Tools/GBA09/TetPlay.cs').read_text()
    guard=(root/'Tools/PlayIntegration/FinishRelease.py').read_text()
    checks={
        'draft':data['state']=='LOCAL_DRAFT_ONLY' and data['regionalPrices'] is None and data['markets'] is None,
        'package':data['package']=='com.midflow.ghostbubble' and ('"'+data['package']+'"') in guard,
        'sku':f'ProposedSku="{data["product"]}"' in event and 'TetSku=TetEvent.ProposedSku' in billing,
        'binding':'Library.Register(ProposedSku,SeasonWorld.Spring)' in event and
                  f'Spring="{data["chapter"]}"' in world and f'Tet="{data["theme"]}"' in world,
        'product':data['unityProductType']=='NonConsumable' and
                  'new ProductDefinition(TetSku,ProductType.NonConsumable)' in billing,
        'chapter':len(regular)+len(seals)==data['stages'] and f'Count={data["stages"]};' in event,
        'presentation':set(data['listings'])=={'vi','en-US'} and all(
            str(data['stages']) in row['description'] and row['title'] for row in data['listings'].values()),
        'grants':data['consumableGrants']==[] and data['grantsFutureChapters'] is False
                 and data['enablesPaidPuzzleAssistance'] is False
    }
    if not all(checks.values()):raise ValueError([k for k,v in checks.items() if not v])
    print('Local draft consistent with Tết runtime. Play availability and checkout NOT_RUN.')

if __name__=='__main__':check()

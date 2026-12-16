"""Generate touch-test routes at the emulator's portrait layout instead of the Editor default."""
from pathlib import Path
import sys,re
from ProbePractice import prepare,inject,require,catalog
from VerifyPractice import execute

def run(folder,flame=False):
    host=prepare(folder)
    viewport=host/'Assets/SweetHalloween/Scripts/GUI/PortraitViewport.cs'
    inject(viewport,'var size = new Vector2Int(Screen.width, Screen.height);','var size = new Vector2Int(720,1280);')
    inject(viewport,'Rect safeArea = Screen.safeArea;', 'Rect safeArea = new Rect(0,0,720,1280);')
    if flame:
        log=folder/'Rescue.log'
        levels=catalog(host)[:3]
        code=execute(host,log,'Rescue',levels,['-seekWins'])
        text=log.read_text(errors='replace')
        wins=re.findall(r'^PRACTICE mode=Rescue .*?level=(\d+) .*result=Win',text,re.M)
        require(code==0 and wins==levels and 'Exception:' not in text,'phone unlock path')
        return
    for mode in ('Rescue','Precision','Boss'):
        log=folder/(mode+'.log')
        code=execute(host,log,mode,[1],['-seekWins'])
        text=log.read_text(errors='replace')
        origin=re.search(r'WIN_AIM level=1 turn=1 origin=\((.*)\) rail=',text)
        require(code==0 and origin and 'result=Win' in text and 'Exception:' not in text,mode)
        print(mode,origin[1],flush=True)

    if (folder.parent/'tactics').is_dir():
        from ProbeEndless import run as wave
        wave(folder/'wave',True)
        log=folder/'banks.log'
        code=execute(host,log,'Precision',catalog(host)[:5],['-seekWins','-campaignNoBoosts'])
        require(code==0 and log.read_text(errors='replace').count('PRACTICE mode=Precision')==5,'bank inputs')

if __name__=='__main__': run(Path(sys.argv[1]).resolve(),sys.argv[2:]==['--flame'])

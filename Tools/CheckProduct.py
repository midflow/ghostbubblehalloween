"""Check callback order and effective settings, independent of screenshot appearance."""
from pathlib import Path
import sys

def ordered(text, *expected):
    pos = 0
    for event in expected:
        i = text.find(event, pos)
        if i < 0:
            raise ValueError('Missing or out of order '+event)
        pos = i + len(event)

def check(root):
    for case in ('phone','tall','phone-vi','tall-vi'):
        vi = case.endswith('-vi')
        text = (root/case/'device.log').read_text(errors='replace')
        ordered(text, 'vi='+str(vi), 'GB_BRIEF mode=None level=1 opening=True shots=25',
                'label=! paused=False', 'GB_BRIEF mode=None level=1 opening=False shots=25',
                'label=+ paused=False', 'label='+('Trợ lực' if vi else 'Boosters')+' paused=True',
                'label='+('Tạm dừng' if vi else 'Pause')+' paused=False',
                'label='+('Tiếp tục' if vi else 'Resume')+' paused=True',
                'SHOT level=1', 'VILLAGE_VICTORY level=1', 'GB_BRIEF mode=None level=2 opening=True')
        print(case, 'brief, info, help, pause, resume, victory and Orbit entry')
    for mode in ('Rescue','Precision','Boss','Endless'):
        text = (root/'practice'/(mode+'.log')).read_text(errors='replace')
        ordered(text,'GB_HINT live=True left=', 'GB_BRIEF mode='+mode+' level=1 opening=True','SHOT level=1')
        if 'label=Start paused=True' in text: raise ValueError('blocking intro')
        print(mode,'opened and played')
    folder = root/'interactions'
    ordered((folder/'toggles.txt').read_text(), 'label=Collection','label=Luna','label=Boo','label=Select',
            'label=Music','GB_OUTPUT music=True muted=True volume=0','label=Sound',
            'GB_OUTPUT music=False muted=True volume=0','label=Haptic','label=Reduced motion')
    ordered((folder/'cold.txt').read_text(),'GB_OUTPUT music=True muted=True volume=0',
            'GB_OPTIONS music=False sound=False haptic=0 reduced=True vi=False')
    ordered((folder/'home.txt').read_text(),'GB_OUTPUT music=True muted=False volume=1',
            'GB_OPTIONS music=True sound=True haptic=1 reduced=False vi=False',
            'label=Settings paused=True','label=Save & Home paused=True','GB_HOME level=1 sequence=1 left=24')
    ordered((folder/'resume.txt').read_text(),'label=Resume','GB_BRIEF mode=None level=1 opening=True shots=24')
    print('Album and selection callbacks, mute state, persisted settings, Home and resume')

def matrix(path):
    text = path.read_text(errors='replace')
    vi = path.stem.endswith('-vi')
    if any(err in text for err in ('E Unity','FATAL EXCEPTION','ANR in ')) or text.count('SHOT level=') != 4:
        raise ValueError(path)
    events = ['vi='+str(vi)]
    for mode in ('Rescue','Precision','Boss','Endless'):
        limit = 12 if mode=='Precision' else 15
        events.extend([f'GB_BRIEF mode={mode} level=1 opening=True shots={limit}',
                       'SHOT level=1',f'left={limit-1} result=Ready',
                       f'GB_BRIEF mode={mode} level=1 opening=False shots={limit-1}',
                       'label='+('Cài đặt' if vi else 'Settings')+' paused=True',
                       'label='+('Nhạc' if vi else 'Music')+' paused=True','GB_OUTPUT music=True muted=True volume=0','GB_OPTIONS music=False',
                       'label='+('Nhạc' if vi else 'Music')+' paused=True','GB_OUTPUT music=True muted=False volume=1','GB_OPTIONS music=True',
                       'label='+('Xong' if vi else 'Done')+' paused=True',
                       'label='+('Chơi lại' if vi else 'Restart')+' paused=True',
                       'label='+('Hủy' if vi else 'Cancel')+' paused=True'])
        events.extend(['label='+('Trang chủ' if vi else 'Home')+' paused=True']*2)
    ordered(text,*events)
    print(path.stem, 'four live shots, updated counters, mute/restore, restart cancellation and confirmed Home')

if __name__ == '__main__':
    if sys.argv[1]=='--matrix':
        matrix(Path(sys.argv[2]))
    else:
        check(Path(sys.argv[1]))

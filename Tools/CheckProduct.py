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
        ordered(text, 'GB_BRIEF mode='+mode+' level=1 opening=True', 'label=Start paused=True','SHOT level=1')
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

if __name__ == '__main__':
    check(Path(sys.argv[1]))

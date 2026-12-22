"""Estimate horizontal offset in the slow pass of the 720×1280 Guest videos.

Run frames.swift VIDEO PATH/TO/FRAMES/THEME for each theme, then
python3 aperture.py PATH/TO/FRAMES PATH/TO/ANDROID/screens.
This is a visual diagnostic, independent of the callback and gameplay checks.
"""
from pathlib import Path
import json, sys
from PIL import Image, ImageChops
from gemini import WORLDS, check

def measure(frames,screens):
    for theme in WORLDS:
        root=frames/theme
        cups=json.loads((screens/f'cup{theme}_720x1280.json').read_text())['cups']
        baseline=Image.open(root/'v0.png').convert('RGB')
        rows=[]
        for i in range(45,76):
            current=Image.open(root/f'v{i}.png').convert('RGB')
            diff=ImageChops.difference(baseline,current)
            widths=[]
            offsets=[]
            for cup in cups:
                x,y=cup['mouth']['x'],cup['mouth']['y']-980
                # Ignore minor changes from compression. Compare midpoints of pixel edges.
                points=[j for j in range(round(x)-30,round(x)+31) if max(diff.getpixel((j,round(y))))>=58]
                if not points:break
                widths.append(len(points))
                offsets.append(round((points[0]+points[-1]+1)/2-x,2))
            if len(widths)==5 and min(widths)>=18:
                rows.append((sum(widths),i,offsets))
            elif rows:
                # The following pulse and TMP reward also cross the scan line.
                # Only the first continuous passage belongs to the bubbles.
                break
        check(rows,theme)
        _,i,offsets=max(rows,key=lambda r:r[0])
        print(theme,'time_s',i/10,'offset_px',offsets)
        check(max(map(abs,offsets))<2,theme)
if __name__=='__main__':measure(Path(sys.argv[1]),Path(sys.argv[2]))

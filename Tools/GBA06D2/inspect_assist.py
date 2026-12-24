"""Compare generated QA variants with the unmodified theme sprites."""
from pathlib import Path
import sys
from PIL import Image, ImageChops
from gemini import WORLDS, check

def inspect(root):
    for theme in WORLDS:
        for key in ('blue','red','green','purple','yellow'):
            with Image.open(root/theme/('assist_'+key+'.png')) as sign, Image.open(root/theme/('normal_'+key+'.png')) as base:
                check(sign.size==base.size==(416,416),key)
                check(sign.getchannel('A').tobytes()==base.getchannel('A').tobytes(),key)
                diff=ImageChops.difference(sign.convert('RGB'),base.convert('RGB'))
                box=diff.getbbox()
                check(box and min(box[:2])>50 and max(box[2:])<366,(theme,key,box))
        print(theme,'5 symbols changed inside the body, alpha unchanged')

if __name__=='__main__':inspect(Path(sys.argv[1]))

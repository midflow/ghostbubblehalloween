"""Stage the private Store Boo icon in a disposable Android export only."""
from pathlib import Path
import hashlib
import sys

def install(export):
    export = Path(export).absolute()
    if export.resolve() != export or not export.is_relative_to(Path.cwd()/'Builds'):
        raise ValueError('Expected isolated export')
    icon = Path('Builds/R01/store/app-icon-512.png').read_bytes()
    if hashlib.sha256(icon).hexdigest() != '1f29f16e505a6b596fb96ebf90f21598f8fe801a1957392ef3bcd84e7a2b7b3b':
        raise ValueError('Unexpected Store icon')
    res = export/'launcher/src/main/res'
    if res.resolve()!=res:
        raise ValueError('Linked resources')
    old = [res/f'mipmap-{dpi}dpi'/(name+'.png')
           for dpi in ('l','m','h','xh','xxh','xxxh')
           for name in ('app_icon','app_icon_round','ic_launcher_foreground','ic_launcher_background')]
    adaptive = [res/'mipmap-anydpi-v26'/(name+'.xml') for name in ('app_icon','app_icon_round')]
    if not all(p.resolve()==p and p.is_file() for p in old+adaptive):
        raise ValueError('Unexpected Unity launcher layout')
    # Share the original PNG. Keep the subject within Android launcher masks.
    dest = res/'mipmap-nodpi'
    dest.mkdir()
    for name in ('app_icon','app_icon_round','store_boo'):
        (dest/(name+'.png')).write_bytes(icon)
    for p in adaptive:
        p.write_text("""<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
    <background android:drawable="@android:color/white"/>
    <foreground>
        <inset android:drawable="@mipmap/store_boo" android:inset="18%"/>
    </foreground>
</adaptive-icon>
""")
    for p in old:
        p.unlink()

if __name__=='__main__':
    install(sys.argv[1])

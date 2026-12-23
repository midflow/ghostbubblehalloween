"""Install a pinned Original face pack into a disposable Guest export only."""
import json, os, shutil, sys, zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'GBA06D1'))
from art import Image, check, sha, write

DIGEST = '7934c5c9a37a369f68a3a5a5b380ef9362ac603d5609538473aa0f230647eb10'
COLORS = ('blue', 'green', 'red', 'purple', 'yellow')


def read(package):
    check(sha(package.read_bytes()) == DIGEST, 'unapproved Original pack')
    with zipfile.ZipFile(package) as z:
        check(z.testzip() is None, 'CRC')
        for line in z.read('SHA256SUMS.txt').decode().splitlines():
            digest, name = line.split('  ', 1)
            check(sha(z.read(name)) == digest, name)
        slots = json.loads(z.read('mapping.json'))['slots']
        check(set(slots) == set(COLORS), 'five colors')
        for name in slots.values():
            check(name.startswith('Approved/'), name)
            with z.open(name) as source, Image.open(source) as im:
                check(im.mode == 'RGBA' and im.size == (416,416), name)
                im.verify()
        return {c:z.read(slots[c]) for c in COLORS}


def patch(path, old, new):
    data = path.read_text()
    check(data.count(old) == 1 and path.resolve() == path.absolute(), path)
    path.write_text(data.replace(old, new))


def stage(package):
    host = Path('Builds/G04/sdk/Assets')
    check(host.resolve() == host.absolute() and os.environ.get('GB_QA05') == '1'
          and os.environ.get('GB_VARIANT') == 'probe', 'requires isolated Guest')
    root = host/'SweetHalloween/Resources'
    dest = root/'Seasons/G07Faces'
    check(dest.resolve() == dest.absolute() and not dest.exists(), dest)
    images = read(package)
    dest.mkdir()
    # Reuse the D2 Editor mask compositor before it processes these shared masks.
    for color in COLORS:
        for prefix, data in [('normal',images[color]),
                             ('assist',(root/f'Seasons/classic/assist_{color}.png').read_bytes())]:
            write(dest, dict(id='G07Faces',assets=[]),
                  dict(slot=prefix+'.'+color,width=416,height=416,ppu=560),data,
                  root/'GlossyV02/bubble_blue_moon.png.meta')
    patch(host/'Editor/SeasonChecks.cs','foreach(string id in SeasonSkin.Worlds)\n        foreach(string color',
          'foreach(string id in new System.Collections.Generic.List<string>(SeasonSkin.Worlds) { "G07Faces" })\n        foreach(string color')
    scripts = host/'SweetHalloween/Scripts'
    patch(scripts/'GUI/VillageArt.cs','public static Sprite Bubble(BallColor color) => color switch',
          '''public static Sprite Bubble(BallColor color)
    {
#if GB_QA05
        if (OriginalFaces.Face(color) is Sprite face) return face;
#endif
        return BaseBubble(color);
    }

    internal static Sprite BaseBubble(BallColor color) => color switch''')
    patch(scripts/'Bubbles/ball.cs','IsStone = stone;', '''IsStone = stone;
#if GB_QA05
        OriginalFaces.Protect(GetComponent<SpriteRenderer>());
#endif''')
    patch(scripts/'Specials/SpecialDisplay.cs','bubble.tag = "empty";','''bubble.tag = "empty";
#if GB_QA05
        OriginalFaces.Protect(sprite);
#endif''')
    probe = host/'CupProbe.cs'
    patch(probe,'_=AdventureArt.Current;', '_=AdventureArt.Current; OriginalFaces.Configure(intent);')
    patch(probe,'if(!Fixture) yield break;', '''var pair=OriginalFaces.Pair();
        while(pair.MoveNext()) yield return pair.Current;
        if(!Fixture) yield break;''')
    shutil.copyfile(Path(__file__).with_name('OriginalFaces.cs'),host/'OriginalFaces.cs')


if __name__ == '__main__':
    stage(Path(sys.argv[1]))

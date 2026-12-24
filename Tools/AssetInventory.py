"""Export audited Unity input paths and default importer settings. Run from repo root."""
import csv
import re
import struct
from pathlib import Path

guids = set()
with open('docs/assets.csv', 'w', newline='') as output:
    writer = csv.writer(output, lineterminator='\n')
    writer.writerow('path guid bytes format pixels importer type maxSize mipmaps compression usage origin license'.split())
    for path in sorted(Path('Assets').rglob('*')):
        if not path.is_file() or path.suffix == '.meta' or path.name.startswith('.'):
            continue
        meta = Path(str(path) + '.meta').read_text()
        def field(name):
            match = re.search(r'^ *' + name + r': *(\S+)', meta, re.M)
            return match[1] if match else ''
        guid = field('guid')
        if not re.fullmatch('[a-f0-9]{32}', guid) or guid in guids:
            raise ValueError(path)
        guids.add(guid)
        fmt = path.suffix[1:].lower()
        with path.open('rb') as source:
            header = source.read(26)
        pixels = ''
        if fmt == 'png':
            pixels = '%dx%d' % struct.unpack('>II', header[16:24])
        elif fmt == 'psd':
            pixels = '%dx%d' % struct.unpack('>II', header[14:22])[::-1]
        importer = re.search(r'^(\w+Importer):', meta, re.M)
        usage = '/'.join(path.parts[1:-1])
        origin, license_status = 'repository', 'unverified'
        if path.name == 'CampaignStars.txt':
            origin, license_status = 'project campaign thresholds', 'project source'
        elif path.name == 'VillagePuzzles.txt':
            origin, license_status = 'project campaign layouts', 'project source'
        elif path.name in ('ModeBoards.txt','PressureStages.txt','Tet2027.txt'):
            origin, license_status = 'project mode layouts', 'project source'
        elif path.parent.name == 'GlossyV02':
            origin, license_status = 'Visual Pack v0.2', 'internal evaluation'
        elif path.parent.name == 'GlossyV04':
            origin, license_status = 'Consolidated v0.4', 'internal evaluation'
        elif path.parent.name == 'GlossyV03':
            origin, license_status = 'Visual Pack v0.3', 'internal evaluation'
        elif path.parts[1] == 'TextMesh Pro':
            origin, license_status = 'Unity uGUI TMP Essential Resources', 'see bundled notices'
        elif path.parent.name == 'Village':
            if path.name == 'Night.png':
                origin, license_status = 'generated for Village', 'prototype'
            elif fmt in ('txt', 'ttf'):
                origin, license_status = 'google/fonts Be Vietnam Pro', 'OFL-1.1'
            else:
                origin, license_status = 'Art Starter v0.1', 'local QA only'
        writer.writerow([path, guid, path.stat().st_size, fmt, pixels, importer[1] if importer else '',
                         field('textureType'), field('maxTextureSize'), field('enableMipMap'),
                         field('textureCompression'), usage, origin, license_status])
print('Unique asset GUIDs:', len(guids))

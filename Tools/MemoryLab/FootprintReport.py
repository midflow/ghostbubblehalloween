"""Summarize matched Development profiles without inferring full-art Release PSS."""
import csv
from hashlib import sha256
import json
from pathlib import Path
from statistics import median
import sys
import zipfile

from Compare import extract, memory


def trial(path):
    info, states = extract(path)
    if (info['dev'], info['render'], info['api']) != ('True', '1220x2712', 'OpenGLES3'):
        raise ValueError('expected native Xiaomi GLES3 development run')
    events = (path/'events.txt').read_text().splitlines()
    # Unity texture memory is an extra check against accidentally selecting legacy.
    if int(events[1].split('texture=')[1].split()[0]) < 20000000:
        raise ValueError('unexpected presentation')
    samples = [memory(path/f'{i:02}.txt') for i in range(1, 12)]
    values = [row['TOTAL PSS'] for row in samples]
    result = dict(run=path.name, menu=values[0], board=values[1],
                  max_pss=max(values), below250_of11=sum(x < 250 for x in values))
    for name in ('TOTAL PSS','Graphics','Code','Native Heap','Java Heap','Private Other','TOTAL SWAP PSS'):
        result[name] = median(row[name] for row in samples[5:])
    mappings = json.loads((path/'11.json').read_text())
    for name in ('dalvik','il2cpp','unity','unnamed'):
        result['end_'+name] = mappings[name]['Pss']/1024
    return states, result


def package(apk):
    with zipfile.ZipFile(apk) as archive:
        dex = sum(i.file_size for i in archive.infolist() if i.filename.endswith('.dex'))
        # The Gradle trials must not silently replace the engine or UI assets.
        payload = {n: sha256(archive.read(n)).hexdigest() for n in archive.namelist()
                   if (n.startswith('lib/') or n.startswith('assets/bin/Data/'))
                   and n != 'assets/bin/Data/boot.config'}
        if not payload or 'lib/arm64-v8a/libunity.so' not in payload:
            raise ValueError('missing Unity payload')
    return payload, dict(dex_bytes=dex, apk_bytes=apk.stat().st_size, sha256=sha256(apk.read_bytes()).hexdigest())


def report(root, paths, output):
    baseline = None
    board = None
    writer = None
    for path in paths:
        states, row = trial(path)
        if board is not None and states != board:
            raise ValueError('replay mismatch')
        board = states
        name = path.name.split('-')[0]
        payload, sizes = package(root/(name+'.apk'))
        if name != 'plain':
            if baseline is not None and payload != baseline:
                raise ValueError('Unity payload mismatch')
            baseline = payload
        row.update(sizes)
        if not writer:
            writer = csv.DictWriter(output, fieldnames=row.keys(), lineterminator='\n')
            writer.writeheader()
        writer.writerow({k: f'{v:.2f}' if isinstance(v, float) else v for k,v in row.items()})


if __name__ == '__main__':
    report(Path(sys.argv[1]), map(Path, sys.argv[2:]), sys.stdout)

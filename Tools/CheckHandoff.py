"""Exercise the one-zip importer in a disposable project and inspect candidate audio."""
import hashlib
import io
import json
import shutil
import struct
import subprocess
import sys
import tempfile
import wave
import zipfile
from pathlib import Path

if len(sys.argv) != 2:
    raise SystemExit("Usage: python3 Tools/CheckHandoff.py GhostBubble_Consolidated_Handoff_v0.4.zip")
src = Path(sys.argv[1]).resolve()
if not __debug__:
    raise RuntimeError("Run checks with Python assertions enabled")
Path("Builds").mkdir(exist_ok=True)
with tempfile.TemporaryDirectory(dir='Builds') as work:
    workspace=Path(work).resolve()
    tools=workspace/'Tools'
    tools.mkdir()
    for name in ['InstallArt.py','InstallGlyphs.py']:
        shutil.copy('Tools/'+name, tools)
    for folder in ['Tools/GlossyV02','Tools/GlossyV03','Tools/GlossyV04','docs/VisualPack']:
        shutil.copytree(folder, workspace/folder)
    assets=workspace/'Assets/SweetHalloween/Resources'
    (assets/'Village').mkdir(parents=True)
    def install(archive):
        return subprocess.run([sys.executable,tools/'InstallArt.py',archive],capture_output=True)
    fake=workspace/src.name
    fake.write_bytes(b'bad')
    assert b'Unrecognized handoff' in install(fake).stderr
    assert install(src).returncode==0
    assert install(src).returncode==0
    paths=list(assets.rglob('*.png'))
    assert len(paths)==81
    for path in paths:
        assert path.read_bytes()==(Path('Assets/SweetHalloween/Resources')/path.relative_to(assets)).read_bytes()
    file=assets/'GlossyV04/logo_ghost_bubble.png'
    meta=file.with_suffix('.png.meta')
    current=meta.read_bytes()
    assert b'textureFormat: 48' in current
    prior=current.replace(b'textureFormat: 48',b'textureFormat: 47')
    meta.write_bytes(prior)
    assert install(src).returncode==0 and meta.read_bytes()==current
    meta.write_bytes(prior+b'# local edit')
    assert b'FileExistsError' in install(src).stderr and meta.read_bytes()==prior+b'# local edit'
    meta.write_bytes(current)
    file.write_bytes(b'local')
    assert b'FileExistsError' in install(src).stderr and file.read_bytes()==b'local'
    print('PASS single-zip install in empty art tree, byte parity for 81 sprites, repeat install, invalid input, local edit preservation')

with zipfile.ZipFile(src) as outer:
    nested = outer.read(src.stem + '/previous/GhostBubble_Audio_Candidates_v0.1.zip')
with zipfile.ZipFile(io.BytesIO(nested)) as audio:
    manifest = json.loads(audio.read('manifest.json'))
    clips = manifest['clips']
    assert len(clips) == len({clip['file'] for clip in clips}) == 16
    for clip in clips:
        data = audio.read(clip['file'])
        assert hashlib.sha256(data).hexdigest() == clip['sha256']
        with wave.open(io.BytesIO(data)) as wav:
            assert (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) == (1, 2, 44100)
            frames = wav.getnframes()
            samples = wav.readframes(frames)
            assert len(samples) == frames * 2
            peak = max(abs(value) for value, in struct.iter_unpack('<h', samples))
            assert 0 < peak < 32767
            assert abs(frames / 44.1 - clip['duration_ms']) < 1
    print('PASS 16 WAV hashes, mono 16-bit 44100 Hz, duration, non-silent and below full scale. Listening NOT_RUN.')

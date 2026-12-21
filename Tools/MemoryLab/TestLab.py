from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
import Compare
from Observe import grouped

class Controls(unittest.TestCase):
    def test_no_identifiers(self):
        text="""a0-b0 rw-p 000 00:01 0 /private/test/libunity.so
Pss: 10 kB
SwapPss: 1 kB
b0-c0 rw-p 000 00:01 0 /private/test/libunity.so
Pss: 5 kB
c0-d0 rw-p 000 00:01 0
Private_Dirty: 3 kB"""
        self.assertEqual(grouped(text),{'unity':{'Pss':15,'SwapPss':1},'unnamed':{'Private_Dirty':3}})
        with self.assertRaises(ValueError):
            grouped('access denied')

    def test_require_complete_board_trace(self):
        with TemporaryDirectory() as tmp:
            root=Path(tmp)
            log=root/'events.txt'
            rows=[]
            for i,stage in enumerate(['menu','board']+['shot']*3+['settled']*6):
                seq=max(0,min(i-1,3))
                rows.append(f'GB_MEM stage={stage} render=720x1600 api=Vulkan dev=True level=1 seq={seq} phase=Ready hash=board{seq}')
            log.write_text('\n'.join(rows))
            self.assertEqual(Compare.extract(root)[1][-1],'board3')
            for bad in [rows[:-1],rows[:-1]+[rows[-1].replace('board3','other')],rows[:3]+[rows[2]]+rows[4:]]:
                log.write_text('\n'.join(bad))
                with self.assertRaises(ValueError):
                    Compare.extract(root)

class MatchedPairs(unittest.TestCase):
    def test_api_and_resolution_guard(self):
        from unittest.mock import patch
        import Pair
        dev=dict(dev='True',render='720x1601',api='OpenGLES3')
        rel=dict(dev,dev='False')
        for wrong in (dict(rel,api='Vulkan'),dict(rel,render='720x1600'),dev):
            with patch.object(Pair,'extract',side_effect=[(dev,('same',)),(wrong,('same',))]):
                with self.assertRaises(ValueError):
                    Pair.pair(Path('a'),Path('b'))

class NativeProfile(unittest.TestCase):
    def test_upload_only(self):
        from Compact import tune
        data = Path('ProjectSettings/QualitySettings.asset').read_bytes()
        changed = tune(data)
        self.assertNotEqual(data, changed)
        for before, after in zip(data.splitlines(), changed.splitlines()):
            if before != after:
                self.assertIn(after.strip(), (b'asyncUploadBufferSize: 4', b'asyncUploadPersistentBuffer: 0'))
        with self.assertRaises(ValueError):
            tune(changed)

    def test_restore_on_failure(self):
        from Compact import candidate
        from unittest.mock import patch
        with TemporaryDirectory(dir='Builds') as tmp:
            root = Path(tmp).resolve()
            with self.assertRaises(ValueError):
                candidate(root, 'rel')
            host = root/'rel'
            (host/'Assets').mkdir(parents=True)
            (host/'Assets/MemoryControl.cs').touch()
            settings = host/'ProjectSettings/QualitySettings.asset'
            settings.parent.mkdir()
            original = Path('ProjectSettings/QualitySettings.asset').read_bytes()
            settings.write_bytes(original)
            with patch('Compact.build', side_effect=RuntimeError('failure')):
                with self.assertRaises(RuntimeError):
                    candidate(root, 'rel')
            self.assertEqual(original, settings.read_bytes())

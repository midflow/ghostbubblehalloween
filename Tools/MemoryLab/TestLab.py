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

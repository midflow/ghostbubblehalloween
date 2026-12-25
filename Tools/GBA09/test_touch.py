"""Synthetic fixture. Real replay traces stay outside Git."""
import contextlib
import io
import json
import tempfile
import unittest
from pathlib import Path
from check_touch import verify

class TraceChecks(unittest.TestCase):
    def setUp(self):
        scratch=tempfile.TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        self.root=Path(scratch.name)
        (self.root/'logs').mkdir()
        (self.root/'logs/0-0.csv').write_text(
            'stage,seed,shots,result,inputs\n1,41,1,Win,"0,0,0,2,A0000001,12,0,B0000002,0,0,8,Win"\n')
        (self.root/'touch.csv').write_text(
            'turn,angle,nominal_cell,pixel_angle,margin,x,y,origin_x,origin_y,ppu,rail_distance,swap,mask,before,cell,banks,after,result\n'
            '1,0,12,0,2,360,400,360,940,80,10,0,0,A0000001,12,0,B0000002,Win\n')
        self.anchor=self.root/'anchor.json'
        self.anchor.write_text(json.dumps(dict(seed=41,theme='lunar_new_year',width=720,height=1280,
            safeArea=[0,0,720,1280],current=dict(x=360,y=940),pixelsPerWorldUnit=80,top=140)))
        self.receipts='GB06_BOARD lunar_new_year 41 A0000001\nG09_TOUCH 1 1 A0000001 0 2 0\nGB06_SHOT 1 12 B0000002 123 Win 0\n'

    def check(self,lines):
        log=self.root/'android.log'
        log.write_text(lines)
        with contextlib.redirect_stdout(io.StringIO()):
            verify(self.root,self.anchor,log)

    def test_complete(self):
        self.check(self.receipts)

    def test_incomplete_or_wrong(self):
        for lines in [self.receipts*2,self.receipts.split('GB06_SHOT')[0],
                      self.receipts.replace('12 B','13 B'),self.receipts.replace('Win','Ready'),
                      self.receipts.replace('0 2 0','1 2 0'),self.receipts.replace('0 2 0','0 3 0'),
                      self.receipts.replace('B0000002','C0000003')]:
            with self.subTest(lines=lines),self.assertRaises(ValueError):
                self.check(lines)

    def test_wrong_geometry(self):
        for key,value in [('top',115),('safeArea',[0,12,720,1256]),('pixelsPerWorldUnit',79)]:
            old=self.anchor.read_text()
            self.anchor.write_text(json.dumps({**json.loads(old),key:value}))
            with self.subTest(key=key),self.assertRaises(ValueError):
                self.check(self.receipts)
            self.anchor.write_text(old)

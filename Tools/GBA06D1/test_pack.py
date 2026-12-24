from import_pack import execute
from art import SIZE,sha,validate
from PIL import Image
from pathlib import Path
import json,zipfile,tempfile,unittest,io,sys

class Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.dir=tempfile.TemporaryDirectory()
        cls.root=Path(cls.dir.name).resolve()/'host/Assets/SweetHalloween/Resources'
        template=cls.root/'GlossyV02/bubble_blue_moon.png.meta'
        template.parent.mkdir(parents=True)
        template.write_bytes(Path(sys.argv[1]).read_bytes())
        cls.items={}
        cls.rows=[]
        # Opaque test swatches inside transparent margins. Never exported to the game.
        for slot,(w,h,u) in SIZE.items():
            name='runtime/tet_viet/'+slot+'.png'
            im=Image.new('RGBA',(w,h))
            im.paste((255,255,255,255),(24,24,w-24,h-24))
            if slot=='cup.front':im.putpixel((25,25),(0,0,0,255))
            raw=io.BytesIO()
            im.save(raw,'PNG')
            cls.items[name]=raw.getvalue()
            cls.rows.append(dict(theme='tet_viet',slot=slot,width=w,height=h,path=name,ppu=u,pivot=[.5,.5],
                                 status='approved',baked_text=False,border=[2]*4 if slot=='cup.plate' else [0]*4))
    @classmethod
    def tearDownClass(cls):cls.dir.cleanup()
    def pack(self,rows,extra=None,version=1):
        p=self.root.parents[2]/'incoming.zip'
        files=dict(self.items)
        files.update(extra or {})
        files['THEME_ASSET_MANIFEST.json']=json.dumps(dict(version=version,assets=rows)).encode()
        with zipfile.ZipFile(p,'w') as z:
            for k,d in files.items():z.writestr(k,d)
            z.writestr('SHA256SUMS.txt',''.join(sha(v)+'  '+k+'\n' for k,v in files.items()))
        return p
    def test_paths(self):
        for n in ('../escape','/absolute','C:/bad','a\\b','THEME_asset_MANIFEST.json'):
            with self.subTest(n=n),self.assertRaises(ValueError):
                execute('validate',self.pack(self.rows,{n:b'bad'}),self.root)
    def test_contract(self):
        for key,value in [('pivot',[.1,.5]),('width',42),('theme','unknown'),('ppu',999),
                          ('path','preview/1.png'),('requires',['missing']),('baked_text',True),
                          ('border',[-1]*4),('slot','normal.red'),('status','concept')]:
            with self.subTest(key=key),self.assertRaises(ValueError):
                execute('validate',self.pack([dict(self.rows[0],**{key:value})]+self.rows[1:]),self.root)
        with self.assertRaises(ValueError):execute('validate',self.pack(self.rows,version=2),self.root)
        with self.assertRaises(ValueError):execute('validate',self.pack(self.rows[:-1]),self.root)
    def test_names(self):
        rows=[dict(a) for a in self.rows]
        rows[0].pop('slot')
        rows[0]['logic_id']='bubble_blue'
        self.assertEqual(execute('validate',self.pack(rows),self.root)['themes']['lunar_new_year']['count'],18)
    def test_restore(self):
        p=self.pack(self.rows)
        for cmd in ('validate','dry-run','stage'):
            self.assertIn('lunar_new_year',execute(cmd,p,self.root)['themes'])
        target=self.root/'Seasons/lunar_new_year'
        self.assertFalse(target.exists())
        tx=execute('import',p,self.root,'tet_viet')
        meta=target/'cup_front.png.meta'
        original=meta.read_bytes()
        self.assertFalse(execute('compare',p,self.root)['themes']['lunar_new_year']['changed'])
        second=execute('import',p,self.root)
        self.assertEqual(original,meta.read_bytes())
        execute('rollback',None,self.root,previous=Path(second['transaction']))
        self.assertEqual(original,meta.read_bytes())
        execute('rollback',None,self.root,previous=Path(tx['transaction']))
        self.assertFalse(target.exists())
if __name__=='__main__':unittest.main(argv=[sys.argv[0]],verbosity=2)

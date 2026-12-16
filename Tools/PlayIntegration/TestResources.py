import unittest
from CheckClient import parse,check_client,PACKAGE
import json,tempfile
from pathlib import Path
from CheckResources import template,validate,unique,export_private

class ResourceContract(unittest.TestCase):
    def test_android_client(self):
        manifest=f"package: name='{PACKAGE}' versionCode='1'"
        sig='Signer #1 certificate SHA-1 digest: '+'ab'*20+'\nSigner #1 certificate SHA-256 digest: '+'cd'*32
        actual=parse(sig,manifest)
        check_client(actual,':'.join(['AB']*20))
        for wrong in ['aa'*20,'ab'*19,'::'+'ab'*20]:
            with self.assertRaises(ValueError):
                check_client(actual,wrong)
        for bad,info in [(sig,'other'),(sig+'\n'+sig,manifest),('',manifest)]:
            with self.assertRaises(ValueError):
                parse(bad,info)

    def test_private(self):
        with self.assertRaises(ValueError):
            json.loads('{"boss":"a","boss":"b"}',object_pairs_hook=unique)
        with tempfile.TemporaryDirectory() as root:
            target=Path(root)/'ids.json'
            export_private(target,list(range(42)))
            self.assertEqual(json.loads(target.read_text()),dict(achievementIds=list(range(36)),boardIds=list(range(36,42))))
            with self.assertRaises(FileExistsError):
                export_private(target,[])
        with self.assertRaises(ValueError):
            export_private(Path(__file__),[])

    def test_export(self):
        mapping=template()
        entries=['<string name="app_id">123456</string>','<string name="package_name">qa.test</string>']
        for group in mapping.values():
            for name in group.values():
                entries.append(f'<string name="{name}">fake_{len(entries)}</string>')
        xml='<resources>'+''.join(entries)+'</resources>'
        ids=validate(xml,mapping,'qa.test')
        self.assertEqual(ids,['fake_'+str(i) for i in range(2,44)])
        for invalid in [xml.replace(entries[3],''),xml.replace('fake_43','fake_2'),
                        xml.replace('qa.test','other'),xml.replace('123456',''),
                        xml.replace(entries[7],entries[7]*2),'<!DOCTYPE resources>'+xml]:
            with self.assertRaises(ValueError):
                validate(invalid,mapping,'qa.test')
        mapping['leaderboards']['boss']='achievement_clears_1'
        with self.assertRaises(ValueError):
            validate(xml,mapping,'qa.test')

if __name__=='__main__':
    unittest.main()

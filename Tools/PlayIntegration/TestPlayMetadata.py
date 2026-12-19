import csv
import json
from pathlib import Path
import re
import tempfile
import unittest
import zipfile

from CheckResources import BOARDS, GROUPS, UNLOCKS, validate
from PlayMetadata import DOCS, export

class PlayMetadataTests(unittest.TestCase):
    def test_runtime_order(self):
        profile=(DOCS.parents[1]/'Assets/SweetHalloween/Scripts/Progression/Profile.cs').read_text()
        source=profile.split('int[][] Thresholds=')[1].split('};')[0]
        values=[list(map(int,m.split(','))) for m in re.findall(r'new\[\]\{([\d, ]+)\}',source)]
        self.assertEqual(values,list(GROUPS.values()))
        self.assertEqual(len(UNLOCKS),36)
        self.assertEqual(len(BOARDS),6)
        mapping=json.loads((DOCS/'PGS_RESOURCE_MAPPING.json').read_text())
        rows=['<string name="package_name">com.midflow.ghostbubble</string>','<string name="app_id">12345</string>']
        for group, slots in [('achievements',UNLOCKS),('leaderboards',BOARDS)]:
            with (DOCS/('PGS_'+group.upper()+'.csv')).open() as f:
                catalog=list(csv.DictReader(f))
            self.assertEqual([x['internal_key'] for x in catalog],slots)
            for item in catalog:
                slot=item['internal_key']
                self.assertEqual(item['google_resource_id'],'')
                rows.append(f'<string name="{mapping[group][slot]}">test_{slot}</string>')
        xml='<resources>'+''.join(rows)+'</resources>'
        self.assertEqual(validate(xml,mapping,'com.midflow.ghostbubble'),['test_'+k for k in UNLOCKS+BOARDS])

    def test_import(self):
        with tempfile.TemporaryDirectory() as tmp:
            out=Path(tmp)/'import.zip'
            export(out)
            with zipfile.ZipFile(out) as f:
                self.assertEqual(set(f.namelist()),{'AchievementsMetadata.csv','AchievementsLocalizations.csv'})
                metadata,localized=[list(csv.reader(f.read('Achievements'+k+'.csv').decode().splitlines())) for k in ['Metadata','Localizations']]
            self.assertEqual(len(metadata),36)
            self.assertEqual(len(localized),36)
            self.assertEqual(len({r[0] for r in metadata}),36)
            self.assertEqual(len({r[1] for r in localized}),36)
            self.assertLessEqual(sum(int(m[5]) for m in metadata),1000)
            for n,(m,t) in enumerate(zip(metadata,localized),1):
                self.assertEqual(len(m),7)
                self.assertEqual(len(t),4)
                self.assertEqual(m[0],t[0])
                self.assertEqual(t[3],'vi')
                self.assertEqual(m[2:5],['False','','Revealed'])
                self.assertEqual(m[6],str(n))
                self.assertTrue(5<=int(m[5])<=200 and int(m[5])%5==0)
                self.assertNotIn(',', ''.join(m+t))

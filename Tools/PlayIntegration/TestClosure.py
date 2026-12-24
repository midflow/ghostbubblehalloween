"""Synthetic evidence only. No device, account, real price or reward."""
import csv
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import AdRecovery
from CheckResources import BOARDS, GROUPS, UNLOCKS
from CheckSandbox import priced
from ReviewAdSeries import series, trend


class PlatformClosure(unittest.TestCase):
    def test_money_cannot_exceed_int64(self):
        self.assertFalse(priced(dict(currencyCode='VND', units=str(2**63))))
        self.assertTrue(priced(dict(currencyCode='VND', units=str(2**63-1))))

    def test_profile_catalog(self):
        src = (Path(__file__).resolve().parents[2] /
               'Assets/SweetHalloween/Scripts/Progression/Profile.cs').read_text()
        compact = ''.join(src.split())
        thresholds = ''.join('new[]{'+','.join(map(str, levels))+'},' for levels in GROUPS.values())
        self.assertIn('Thresholds={'+thresholds+'};', compact)
        self.assertEqual(list(GROUPS), ['clears','stars','score','perfect','daily','companions'])
        self.assertEqual(len(set(UNLOCKS)), 36)
        self.assertIn('if(weeklyRewards>0)achievements|=1L<<35;', compact)
        keys = dict(campaign='bestScore', orbit='records[(int)ModeGame.Rounded]',
                    rescue='Maximum(ChallengeMode.Rescue)', boss='Maximum(ChallengeMode.Boss)',
                    survival='survivalScore', precision='Maximum(ChallengeMode.Precision)')
        self.assertEqual(set(BOARDS),set(keys))
        self.assertIn('returnnew[]{'+','.join(keys[k] for k in BOARDS)+'};',compact)

    def test_session_and_late_memory_peak(self):
        with tempfile.TemporaryDirectory() as folder:
            paths = []
            for i in range(10):
                path = Path(folder)/str(i)
                path.mkdir()
                paths.append(path)
                (path/'session.txt').write_text('a'*32)
                health=dict(events=AdRecovery.incident_counts('',AdRecovery.GUEST,0),
                            same_process=True,target='emulator',package=AdRecovery.GUEST)
                (path/'health.json').write_text(json.dumps(health))
                start = i*100000
                with (path/'memory.csv').open('w',newline='') as f:
                    writer = csv.writer(f)
                    writer.writerow(AdRecovery.FIELDS)
                    for j in range(71):
                        writer.writerow([start+j*1000, (720 if j==11 else 320)*1024, 8192,
                                         10,20,30,40,0,800000,0,0,0,1,0,'game',''])
                (path/'events.txt').write_text(''.join(
                    f'{start+n*1000} video {tag}\n' for n,tag in
                    enumerate(['requested','loaded','shown','earned','dismissed'], 5)))
            (paths[-1]/'session.txt').write_text('b'*32)
            with self.assertRaises(ValueError):
                list(series(paths))
            (paths[-1]/'session.txt').write_text('a'*32)
            summary=list(series(paths))
            self.assertEqual(len(summary),10)
            self.assertEqual(summary[0]['peak'],320)
            self.assertEqual(summary[0]['recovery_peak'],720)
            self.assertEqual(summary[0]['post_60'],320)
            with self.assertRaises(ValueError):
                list(series(paths[::-1]))
            summary[0]['tail_median']=901
            for r in summary[-3:]:
                r['tail_median']=390
            self.assertEqual(trend(summary)['tail_median']['change'],70)
            health['events']['am_crash']=1
            (paths[-1]/'health.json').write_text(json.dumps(health))
            with self.assertRaisesRegex(ValueError,'incident'):
                list(series(paths))

    def test_incidents_are_scoped_to_package_and_current_capture(self):
        log="""1.000  1 2 I am_kill: [0,5,com.midflow.ghostbubble.qa,0]
2.000  1 2 I am_anr: [0,5,com.midflow.ghostbubble.qa,0]
2.010  1 2 I am_crash: [0,5,com.midflow.ghostbubble.qa:service,0]
2.015  1 2 I am_proc_died: [0,5,com.midflow.ghostbubble.qa,0]
2.030  1 2 I am_kill: [0,5,com.midflow.ghostbubble,0]"""
        self.assertEqual(AdRecovery.incident_counts(log,AdRecovery.GUEST,2000),
                         dict(am_kill=0,am_anr=1,am_crash=1,am_proc_died=1))
        self.assertEqual(AdRecovery.incident_counts(log,AdRecovery.PACKAGE,2000),
                         dict(am_kill=1,am_anr=0,am_crash=0,am_proc_died=0))

    def test_process_change_stops_capture(self):
        with tempfile.TemporaryDirectory() as folder, patch.object(AdRecovery,'shell',return_value='345'):
            with self.assertRaisesRegex(ValueError, 'process changed'):
                AdRecovery.capture(Path(folder)/'cycle', 'video', expected_pid='123')

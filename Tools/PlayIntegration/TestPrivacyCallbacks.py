"""Run the bridge's consent methods with synchronous and deferred SDK doubles on a JVM."""
from pathlib import Path
import os
import subprocess
import tempfile
import unittest


class PrivacyCallbacks(unittest.TestCase):
    def test_routing(self):
        src = Path(__file__).with_name('GuestAds.java').read_text()
        # Keep production control flow verbatim. No ad SDK or Android VM is loaded here.
        methods = (src[src.index('    private static boolean underPressure'):src.index('    public static String privacyState')] +
                   src[src.index('    private static void discard()'):src.index('    private static void bind(Activity')] +
                   src[src.index('    private static boolean permitted()'):src.index('    // UMP permission')] +
                   src[src.index('    public static void start(Activity'):src.index('    private static boolean available(')] +
                   src[src.index('    private static void preload('):src.index('    public static void atBreak(')] +
                   src[src.index('    public static void cancel(Activity'):src.rindex('}')])
        stub = Path(__file__).with_name('PrivacyFixture.java.in').read_text()
        with tempfile.TemporaryDirectory() as temp:
            java = Path(temp)/'PrivacyFixture.java'
            java.write_text(stub.replace('// BRIDGE_METHODS', methods))
            exe = str(Path(os.environ['JAVA_HOME'])/'bin/java') if 'JAVA_HOME' in os.environ else 'java'
            proc = subprocess.run([exe,str(java)],text=True,capture_output=True,timeout=40)
            self.assertEqual(proc.returncode,0,proc.stdout+proc.stderr)
            self.assertIn('consent routing passed',proc.stdout)

    def test_memory_stop_precedes_ad_and_reward(self):
        text = Path(__file__).with_name('GuestAds.java').read_text()
        video = text.split('private static void loadVideo(',1)[1]
        self.assertLess(video.index('underPressure(current)'),video.index('ad.show('))
        cs = Path(__file__).with_name('PlayBridge.cs').read_text().split('IEnumerator AwaitVideo(',1)[1]
        guard = cs.index('if (state==id+":memory")')
        self.assertIn('yield break;',cs[guard:cs.index('if (preview)')])
        self.assertIn('state==id+":earned"',cs[:guard])

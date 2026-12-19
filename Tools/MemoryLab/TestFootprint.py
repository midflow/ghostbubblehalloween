from pathlib import Path
import unittest
from xml.etree import ElementTree as ET

from Footprint import ANDROID, APP, TOOLS, allocator, defer, shrink_debug


class FootprintTests(unittest.TestCase):
    def test_block_sizes_do_not_override_camera_or_existing_settings(self):
        src = 'gfx-threading-mode=4\nhdr-display-enabled=0\n'
        result = allocator(src)
        self.assertTrue(result.startswith(src))
        keys = result[len(src):].splitlines()
        self.assertEqual(len(keys), 7)
        for line in keys:
            self.assertRegex(line, '^memorysetup-[a-z-]+-allocator-block-size=(1048576|2097152|4194304)$')
        with self.assertRaises(ValueError):
            allocator(result)

    def test_only_defer_work_manager(self):
        src = b'<manifest xmlns:android="http://schemas.android.com/apk/res/android"><application><provider android:name="other"/></application></manifest>'
        result = defer(src)
        app = ET.fromstring(result).find('application')
        self.assertEqual(app.get(ANDROID+'name'), APP)
        first, startup = app.findall('provider')
        self.assertEqual(first.get(ANDROID+'name'), 'other')
        self.assertEqual(startup.get(ANDROID+'name'), 'androidx.startup.InitializationProvider')
        self.assertEqual(startup.get(ANDROID+'authorities'), '${applicationId}.androidx-startup')
        node, = startup.findall('meta-data')
        self.assertEqual(node.get(ANDROID+'name'), 'androidx.work.WorkManagerInitializer')
        self.assertEqual(node.get(TOOLS+'node'), 'remove')
        with self.assertRaises(ValueError):
            defer(result)

    def test_only_debug_shrinking(self):
        src = 'debug {\n            minifyEnabled false\n}\nrelease {\n            minifyEnabled false\n}'
        result = shrink_debug(src)
        self.assertEqual(result.split('release')[1], src.split('release')[1])
        self.assertIn("proguardFiles 'guest-rules.pro'", result)
        with self.assertRaises(ValueError):
            shrink_debug(result)

    def test_different_renderer_or_board_cannot_be_paired(self):
        from io import StringIO
        from unittest.mock import patch
        from FootprintReport import report, trial
        for wrong in ({'api':'Vulkan'}, {'render':'720x1601'}, {'dev':'False'}):
            info = dict(api='OpenGLES3', render='1220x2712', dev='True')
            info.update(wrong)
            with patch('FootprintReport.extract', return_value=(info, ())):
                with self.assertRaises(ValueError):
                    trial(Path('test'))
        paths = [Path('base-native'), Path('other-native')]
        for board, payload in [('b', 'same'), ('a', 'different')]:
            with patch('FootprintReport.trial', side_effect=[('a', {}), (board, {})]), \
                    patch('FootprintReport.package', side_effect=[('same', {}), (payload, {})]):
                with self.assertRaises(ValueError):
                    report(Path('test'), paths, StringIO())

    def test_boot_config_is_only_allowed_unity_difference(self):
        import tempfile
        from zipfile import ZipFile
        from FootprintReport import package
        with tempfile.TemporaryDirectory() as tmp:
            def digest(config, ui):
                path = Path(tmp)/'test.apk'
                with ZipFile(path, 'w') as z:
                    z.writestr('lib/arm64-v8a/libunity.so', b'unity')
                    z.writestr('assets/bin/Data/boot.config', config)
                    z.writestr('assets/bin/Data/ui', ui)
                return package(path)[0]
            before = digest('base', 'original')
            self.assertEqual(before, digest('changed', 'original'))
            self.assertNotEqual(before, digest('base', 'replacement'))

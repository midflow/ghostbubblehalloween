import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from zipfile import ZipFile
import NativeSymbols as symbols


class SymbolChecks(unittest.TestCase):
    @patch('NativeSymbols.subprocess.check_output')
    def test_debug_artifact_must_have_symbols(self, read):
        read.return_value='Build ID: 12345678'
        with self.assertRaises(ValueError):
            symbols.build_id(Path('libunity.so'),True)
        read.return_value+='\n.symtab'
        self.assertEqual(symbols.build_id(Path('libunity.so'),True),'12345678')

    def test_mismatched_engine(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp)
            bundle=root/'upload/game.aab'
            bundle.parent.mkdir()
            with ZipFile(bundle,'w') as z:
                for name in ['unity','main','il2cpp']:
                    z.writestr('base/lib/arm64-v8a/lib'+name+'.so',b'matching')
            for sub in ['sdk/Library/Bee/artifacts/Android/libunity/arm64-v8a/libunity.sym.so',
                        'Variations/il2cpp/Release/Symbols/arm64-v8a/libmain.sym.so',
                        'upload/unityLibrary/build/il2cpp_arm64-v8a_Release/libil2cpp.sym.so']:
                p=root/sub
                p.parent.mkdir(parents=True)
                p.write_bytes(b'matching')
            with patch.object(symbols,'ENGINE',root), patch.object(symbols,'build_id',lambda p,*args:p.read_text()):
                self.assertEqual(len(symbols.collect(bundle)),3)
                p.write_bytes(b'different')
                with self.assertRaisesRegex(ValueError,'No matching symbols'):
                    symbols.collect(bundle)

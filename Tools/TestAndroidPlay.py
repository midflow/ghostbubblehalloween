import unittest
from MeasureAndroidPlay import rescue_selected,summarize

class AndroidPlay(unittest.TestCase):
    def test_sequence(self):
        self.assertIn('fps=50.00',summarize([0,20000000,40000000]))
        for times in ([0,1],[0,1,1],[0,3,2]):
            with self.assertRaises(RuntimeError):
                summarize(times)

    def test_screen(self):
        menu='GB_TAP scene=menu label=Ghost Rescue • 17/30 paused=False'
        self.assertTrue(rescue_selected(menu))
        self.assertTrue(rescue_selected(menu.replace('Ghost Rescue','Cứu ma')))
        for invalid in (menu.replace('17','117'),menu.replace('17','18'),menu+'\nGB_BRIEF mode=Rescue',
                        menu+'\nGB_TAP scene=menu label=Back'):
            self.assertFalse(rescue_selected(invalid))

if __name__=='__main__':
    unittest.main()

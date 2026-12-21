"""Refresh disposable QA source without touching the 99-stage release limit."""
from pathlib import Path
import shutil
host=Path('Builds/G04/sdk/Assets')
assert host.resolve().is_relative_to(Path('Builds').resolve())
for d in ('Scripts','Editor'):
    shutil.copytree(Path('Assets/SweetHalloween')/d, host/'SweetHalloween'/d,dirs_exist_ok=True)
level=host/'SweetHalloween/Scripts/Bubbles/LevelData.cs'
text=level.read_text()
assert text.count('const int CampaignLength = 99;')==1
level.write_text(text.replace('const int CampaignLength = 99;', 'const int CampaignLength = 150;'))
shutil.copy('Tools/GBA04/VisualExport.cs',host/'Editor')

shutil.copy("Tools/GBA04/AdventureAtlas.cs",host/"Editor")

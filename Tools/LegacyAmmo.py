"""Decode pre-PRODUCT-17 inputs in disposable historical hosts only.
These routes consumed RNG when a color disappeared. Never inject this into a
shipping tree, discovery, or current-rule regression. Keep original inputs exact.
"""
from pathlib import Path
from ProbePractice import inject, require

def install(host):
    host=host.resolve()
    require(host.name=='host' and host.is_relative_to(Path('Builds').resolve()),'historical QA copy required')
    source=host/'Assets/SweetHalloween/Scripts/Bubbles/mainscript.cs'
    original=source.read_bytes()
    require(b'GB_AMMO' in original,'unexpected runtime')
    inject(source,'        GetColorsInGame();\n#if UNITY_EDITOR || DEVELOPMENT_BUILD',
        '''        GetColorsInGame();
#if UNITY_EDITOR
        // Reproduce the old palette policy without reading any expected color.
        foreach (var slot in new[]{boxCatapult,boxSecond})
        {
            var obj=slot.GetComponent<Grid>().Busy;
            if (!obj || colorsDict.Count==0 || obj.CompareTag("Ball")) continue;
            var color=obj.GetComponent<ColorBallScript>();
            if (!colorsDict.ContainsValue(color.mainColor))
                color.SetColor(colorsDict[LevelData.ShotColorIndex(colorsDict.Count)]);
        }
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD''')
    print('Historical ammo rules in disposable host',flush=True)
    return source,original

"""Only patch the isolated QA host, preserving natural draws outside explicit QA intent."""
from pathlib import Path
host=Path('Builds/G04/sdk/Assets')
if host.resolve()!=Path.cwd()/host or not (host/'CupProbe.cs').is_file():
    raise RuntimeError('invalid guest host')
def inject(file,anchor,code):
    p=host/'SweetHalloween/Scripts/Bubbles'/file
    text=p.read_text()
    if p.is_symlink() or p.resolve()!=Path.cwd()/p or text.count(anchor)!=1:
        raise RuntimeError(file)
    p.write_text(text.replace(anchor,anchor+'\n#if GB_QA05\n'+code+'\n#endif'))
inject('LevelData.cs','AttemptSeed = restoredSeed ?? Environment.TickCount;',
       '        if(CupProbe.Seeded && !checkpoint && !ChallengeRun.Active) AttemptSeed=1729;')
inject('Pot.cs','internal void Catch(int points)\n    {',
       '        if(CupProbe.Seeded) Debug.Log($"GB06_CATCH {System.Array.IndexOf(mainscript.Instance.scorePots,this)} {points}");')
inject('mainscript.cs','        Cup?.Shot(Session.Sequence,launchSide,FirstWall,\n            Specials.LastSecond!=SpecialKind.None ? 2 : Specials.LastFirst!=SpecialKind.None ? 1 : 0);',
       '        if(CupProbe.Seeded) Debug.Log($"GB06_SHOT {Session.Sequence} {attachment} {board.Model.Fingerprint():X8} {Score} {Session.Phase} {GhostBubble.Progress.Current.coins}");')

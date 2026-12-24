"""The two Tết harnesses must partition all 18 playable slots exactly."""
from pathlib import Path

resources=Path(__file__).resolve().parents[3]/'Assets/SweetHalloween/Resources'
seals=tuple(int(line.split()[1]) for line in (resources/'TetSeals.txt').read_text().splitlines())
regular=tuple(int(line.split()[2]) for line in (resources/'Tet2027.txt').read_text().splitlines()
              if int(line.split()[2]) not in seals)
if seals!=(5,6,10,12,15,17,18) or sorted(seals+regular)!=list(range(1,19)):
    raise ValueError('Invalid Tết routing')

policies={
    'random':'value=random.NextDouble();',
    'largest':'value=(pop?group.Count:0)+random.NextDouble()*.01;',
    'score':'value=(pop?GameSession.PopScore(group.Count)+drop.Sum(i=>GameSession.DropScore(i,game.ComboCount)):0)+random.NextDouble()*.01;',
    'noSwap':'if(swap!=0) continue;',
    'noSpecial':'if(mask!=0) continue;',
    'immediate':'if(mask!=0) value+=100000;',
    'wrongOrder':'value=pop ? -group.Count-drop.Count-30*group.Count(targets.Contains) : -100000; value+=random.NextDouble()*.01;'
}

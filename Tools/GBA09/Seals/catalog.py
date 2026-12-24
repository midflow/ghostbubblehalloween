"""The two Tết harnesses must partition all 18 playable slots exactly."""
from pathlib import Path

resources=Path(__file__).resolve().parents[3]/'Assets/SweetHalloween/Resources'
seals=tuple(int(line.split()[1]) for line in (resources/'TetSeals.txt').read_text().splitlines())
regular=tuple(int(line.split()[2]) for line in (resources/'Tet2027.txt').read_text().splitlines()
              if int(line.split()[2]) not in seals)
if seals!=(5,6,10,12,15,17,18) or sorted(seals+regular)!=list(range(1,19)):
    raise ValueError('Invalid Tết routing')

# Campaign rules
Use zero-based row-major IDs 11r+c. Odd rows are shifted right 0.33 world units. Column pitch is 0.67, row pitch 0.58. Left/right stay on the same row. Above and below use c and c+1 on odd rows, c and c−1 on even rows. Clip each coordinate before indexing. XML provides 70 rows. One additional row is reserved for shots.

A gesture starts inside the camera away from interactive UI. Release above the launcher threshold. Swapping, pause, a moving Vertical board and an unresolved shot prevent a new launch. Aim casts a circle and previews one wall reflection. A normal impact selects the nearest vacant neighbor within 1.1 units, breaking ties by cell ID. The Vertical ceiling only accepts row zero. Misses, invalid placement and lost projectiles consume a single shot. Active flight is capped at eight scaled seconds.

An attached normal shot floods its color. Fewer than three distinct cells stay. Otherwise remove n cells and award 5n(n+1). One group damages each adjacent two-layer wax once. Stone and covered colors support neighbors but cannot match. Vertical anchors are occupied row-zero cells. Rounded anchors are the central ghost. Drop everything unreachable, including isolated singles. Pots and bugs retain physics bonuses outside the logical pop score.

Vertical starts with one credit per empty top slot. Removing an original top target earns one credit. Six credits win. Rounded wins when only the ghost and optional stone remain after falling. Evaluate success before zero moves. A paid-in-gems rescue reopens the lost session once extra shots are available. Pop, star flight and ghost travel are presentation. Legacy color and fire boosts remain inventory actions separate from future earned specials.

## Deterministic score settlement

Pops retain 5n(n+1). At detachment, a bubble earns the lane value of its logical column before any visual drift. Outer pairs pay 100, columns 2–3 and 7–8 pay 500 and the central three pay 1000. Double the cup component from combo six. Add 25 per combo step, capped at 75 per detached bubble. The cup and creature callbacks provide audiovisual feedback only. Animated offspring and victory cleanup do not add points.

Winning a campaign board adds 650 per unused shot once before saving. This bonus cannot satisfy a score objective to cause the win. Challenges retain their independent medal rules. Preserve existing best scores, stars and saved checkpoint totals. Future score submissions should distinguish scoring versions.

## Mode targets and results · PRODUCT-14

New campaign attempts use the original XML with the established legacy links. Active layout-v1 saves resume their own board and cup. Opening tips are non-modal and expire on aim or after reading time. The ! control pauses play for a second look. The amber rails mark the inner faces of the colliders. The ball center reflects one radius inside them.

Challenge modes require at least three launches. Rescue, Precision and Boss also require three pumpkin lanterns. A shot removing a bubble or breaking a cover lights one lantern regardless of cascade size. If all targets vanish early, a new row provides targets to complete the lantern challenge. Campaign wins retain their original rules.

The Modes menu and locked-stage checks run in the regular game. Only batch Editors can start a locked stage. The art build guard is independent. Each finite mode saves a separate best score and medal count, awards clearCoins once on first clear and unlocks only the next stage. A lower replay never takes medals away. A loss can update a personal high score. Leaving a mode discards the attempt and preserves the campaign checkpoint.

- Rescue gives 15 shots to release all three marked ghosts. A match beside a web, a spell breaking the web or dropping its carrier counts once. Emptying the ceiling does not rescue a ghost.
- Precision gives 12 shots and alternates required wall banks from stage 4. A second slip loses, or the first slip every fifth stage. Remove any six marked top-row bubbles. A gold marker identifies a collectible. The three medal slots measure efficiency independently.
- Boss gives 15 shots. Each removal deals one damage, breaking a cover adds three and activating a pair adds ten. From stage three all armor must break. A broken cover or paired spell blocks the scheduled counter. At half health the counter becomes a curse every two turns. The counter shows remaining HP. Stage health rises from 36 to 81.
- Wave Run (internal Endless) replaces the board and replenishes shots every wave. The quota starts at 12, rises by two per wave and caps at 32. The budget drops by one every two waves to a floor of eight. The 30 layouts rotate. Waves 1–8 require four lanterns, 9–16 five, and later waves six. A marked exposed bubble releases a bomb, line or prism on impact or pop. No wave awards a medal or coin.

Win within par for three medals, within two more shots for two, otherwise one. Par never extends the budget. See [the current trials](TACTICAL_TRIALS.csv). The last result shows this attempt's medals separately from the best record. Presentation reads settled totals and has no authority to grant rewards.

## Pressure modes · PRODUCT-12

New Time Attack starts use 39 minus half the stage number rounded down, in seconds. Old checkpoints retain their original deadline. Time advances at 20 active ticks per second in Playing. At expiry no new launch is accepted. A shot in flight settles once, including its popped runes and detachments. A full clear wins first. Otherwise apply expiration, pending drops and line checks before shot exhaustion. Modal pauses freeze time. Between shots the three new modes share one local checkpoint separate from campaign. Beginning another pressure attempt replaces that slot on capture.

Survival keeps the board and spells. Each descent shifts the ceiling by 0.58 world units. Every second step feeds a pair at the top, preserving odd-row parity and reindexing existing cells by 22. New colors use the seed, row index and 30 Wave Run templates. A cleared board immediately refills. Intervals start at nine seconds and shorten by half a second per four rows to three seconds. The lowest edge touching the line ends play. Boss misses lower the board every two misses, every miss during rage. Rescue from stage eight uses two misses. Clear All from stage thirteen uses three. A miss here means no match, fall or special cast. Previous quota-based Endless records remain under Wave Run.

Both finite pressure modes require zero occupied cells. K opens with same-color contact or matching neighbors of the key color. ! loses its cover beside a match. A popped star adds four seconds up to twelve total, or freezes a Survival feed for two seconds. Bomb hits neighbors, Line targets a row, Prism sweeps the underlying color. IDs enqueue once on pop in removal order. Falling markers give drop credit without firing. No rune grants currency. The visible star and K/! marks are provisional.

## PRODUCT-16/17
Rescue stages 4–30 spend one flame unit per settled turn. Elite capacity is 5, otherwise 7, plus one on variant two. Breaking the outer silk offsets a drain. Saving a ghost refills, including on the final unit. No other mode uses flame. The warning begins at two.

A loaded bubble stays the same even if its last board color disappears. Only new draws read the current palette. Swapping exchanges the two actual objects. Pressure feeds never draw ammunition. Two consecutive shots without detachments queue two steps in addition to any elapsed timer step. Settle after flight. Row pairs shift occupied cells by 22 preserving parity and world geometry. Store pivot, rows, half step, tick fraction, dry count, runes, ammo slots, cursor, seed and assistance only at stable boundaries. An interrupted flight resumes the last complete checkpoint.

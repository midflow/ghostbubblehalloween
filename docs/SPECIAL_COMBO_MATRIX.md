# Earned specials · proposed S03 specification
Award at most one special per resolved normal shot. Use highest qualifying row from bottom upward. Thresholds are playtest hypotheses. No inventory debit or real-money grant. Select a charged slot and aim. Combine two occupied slots before firing to consume both atomically. On rejected input consume neither. See OBSTACLE_INTERACTION_MATRIX for every effect.

|ID|Earn|On contact|Motion, VFX, audio, haptic|
|---|---|---|---|
|P Pumpkin Bomb|5 matched|Hex radius 1|squash, amber ring, thump, short pulse|
|W Witch Rocket|6 detached|nearest of three axes to aim|wind-up, violet trail, whistle, tap|
|T Thunder Spell|3 scoring shots in sequence|nearest four linked targets|zigzag, blue arcs, crackle, two taps|
|R Rainbow Orb|8 matched|all exposed cells of first color struck|spin, spectral dust, chime, swell|
|G Ghost Orb|bank shot detaches 8|phase to first color behind blocker, pop its group|fade, wisps, whisper, soft tick|
|I Inferno Ball|12 detached|first six destructible cells along ray|coil, embers, roar, firm pulse|

|Pair|Single bounded resolution|
|---|---|
|PP|Blast radius 3|
|PW|Three parallel lines centered on impact|
|PT|Four chain endpoints each blast radius 1|
|PR|Blast radius 1 at each exposed target-color cell|
|PG|Blast radius 2 behind first obstacle|
|PI|Six ray cells each blast radius 1|
|WW|All three axes through impact|
|WT|One axis then four jumps from each end|
|WR|Horizontal sweep of each row containing target color|
|WG|Sweep first occupied axis beyond blocker|
|WI|Three parallel piercing rays of six cells|
|TT|Eight jumps, preferring unique targets|
|TR|Four jumps from every exposed target-color cell|
|TG|Four jumps ignoring line of sight|
|TI|Six piercing cells each seed two jumps|
|RR|Clear exposed cells of first two distinct colors hit in ray order|
|RG|Choose first color beyond cover, clear exposed copies|
|RI|Clear exposed target color and pierce six along original ray|
|GG|First two distinct groups behind cover|
|GI|Pass first obstacle then burn six cells|
|II|Three axes pierce six cells each way|

Freeze occupancy before expansion. Resolve equal distances by cell ID. Union affected cells once, mark activations by shot, cap expansion at board capacity and never mint another special from secondary effects. Without a color use first reachable normal in distance order, otherwise fizzle. Apply explicit mission events only, then run connectivity once. Test every pair in both orders, same-type pairs with two charges, zero targets, overlaps, blocked routes, protected actors, retry and duplicate callbacks. Use one feedback envelope per pair, respect reduced motion and haptic settings.

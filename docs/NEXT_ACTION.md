# Continue v1.3 · S02–09

Runtime 5ac9e7b14cb3f11ed7e5b5c89902a0a1d404ac8d on codex/gb-s02-village. Restore with the v0.4 archive per README. Verify main and local edits before work.

1. Keep ReplayInputs, PhysicsBaseline and UnityWins separate. Run both Tools/ReplayParity.sh and Tools/VerifyWins.sh. Seed 1729 has seven verified wins at fixed cadence. Reproduce the variable-frame sensitivity around level 41 turn 8 using the rail and launcher logs before changing any runtime geometry. Keep shot budgets intact.
2. Exercise different seeds, aspect ratios, timed inputs and Orbit separately. Confirm cover interactions, long challenge runs, interruptions and economy abuse cases. Keep drafts 100–150 staged.
3. Preserve PR review chain and commercial art restrictions. See QA_STATUS and ACTIVE_BLOCKERS. No paid services or production changes.

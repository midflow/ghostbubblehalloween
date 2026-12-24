# GBA-05 · Campaign and player experience

For each of 150 boards use seeds 1729, 42 and 2026. CampaignAudit.Load reads the original 99 and the 51 authored candidates. Apply bridges and Village overrides before solving. Re-feed the decisions on a fresh model and compare outcome and final fingerprint. See the route CSV and per-level balance summary.

|Automated policy|Wins|Limitations|
|---|---:|---|
|Heuristic without retries|428/450|Not a human play session|
|Search including alternate strategies|437/450|No purchase or shot override|
|Noisy heuristic plus occasional random angle|379/450|70 budget failures and one path failure. Not calibrated against players|

Winning model routes used a median of 8 shots and had a median of 11 left. Five model wins took two shots, on Orbit 65 and 67 and all three seeds of Classic 68. Reproduce these with actual contacts before designing a versioned layout adjustment. The model omits earned spells and dynamic Unity effects. No claim of natural difficulty or guaranteed solvability for every seed.

Boards 32, 38 and 53 required the Unity evidence instead. Verified inputs for 32, 33, 37, 38, 41, 48 and 53 won on 1729 in the isolated restored baseline. This covers a free route per ID in combination with the model. Only 41 and 32 have the full frozen three-seed cadence suite. Do not enable the 51 additions in the production release based solely on this coverage.

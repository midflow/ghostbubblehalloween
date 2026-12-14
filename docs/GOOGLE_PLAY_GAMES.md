# Platform roadmap
IPlatformService and IPurchaseService have an offline provider with explicit unavailable results. No SDK selection, authentication, network requests or cloud writes in this sprint. Before device integration pin supported official versions after checking current Unity and Android compatibility. Verify the chosen identity and signing certificate before OAuth configuration.

After Save 2.0, offer optional PGS v2 authentication and Saved Games. Keep play local on cancel, failure or disconnect. Bind requests to account and revision. Discard late callbacks after sign-out or switching. Reject cross-profile snapshots. On conflict merge monotonic campaign progress and best scores by maximum and owned collection IDs by union. Reconcile spends, purchases and rewards through their ledger. If ambiguous keep both snapshots for explicit recovery, never sum balances or lives.

Propose 36 achievements across campaign, precision, rescues, collections and streaks. Six boards cover campaign score, Orbit, Rescue, Boss, Endless and Precision. Queue idempotent unlocks offline. Verify event support separately. Client scores are untrusted and cloud saves cannot verify receipts.

S07 prototype implements MemoryPlatform and ProfileSync for offline, stale-write and account-conflict fixtures. Production SDK, cloud download and live achievement submission remain disconnected. Use the [official Unity setup](https://developer.android.com/games/pgs/unity/unity-start) for the selected identity once test credentials are available.

Candidate reviewed against the [official plugin release](https://github.com/playgameservices/play-games-plugin-for-unity/releases/tag/v2.3.0). v2.3.0 references play-services-games-v2 22.1.0. No dependency installed or compatibility claim made. Test with the selected Android identity and test certificate in a separate integration build before pinning.

# Economy and legacy store
S01 retains current gems, lives, boosters and the existing rescue offer of 12 shots for 12 gems. Never infer real purchase quantity from a UI label. Store initialization, BuyItem calls and temporary UI grants have been removed from the game path. QA purchase buttons are disabled. The offline provider issues no receipts.

The obsolete store and six JARs are archived outside Assets. Inspect the merged APK for unwanted billing declarations. Future purchases require official support, catalog SKU quantities, verified receipts, durable transaction deduplication and restore tests.

The Economy class contains provisional values. First clears earn 15 coins, 5 energy and a token. Each additional star earns 5 coins. Daily claim gives 20 coins and daily stage victory 35. Five unique weekly wins earn 80. A companion costs 4 tokens and 60 coins. The QA Magic menu spends 10 energy per selected charge, persisted with its checkpoint. Earned charges and legacy booster counts stay separate. Measure no-spend completion and repeat play before tuning. No paid backend or advertising.

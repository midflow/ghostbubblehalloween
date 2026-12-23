# GBA-07B · Original Guest

Owner accepted 07A B and authorized six PNGs from GBA07A_Special_Review.zip for Guest. The old review restriction remains relevant to publication. Original defaults to the approved normal faces and new spell icons in this APK only. No preference is written. To compare on a connected device, restart the QA activity with `--ez gba07b false` to keep 07A B without new spells. Omit that flag on a fresh launch for 07B. An existing saved seasonal selection still takes precedence.

Follow the [isolated host setup](../GBA06D2/README.md). With the three unchanged archives in Downloads run

```bash
in="$HOME/Downloads"
bash Tools/GBA06D2/guest.sh "$in/GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip" d2g7ba "$in/GBA07A_Codex_Input.zip" "$in/GBA07A_Special_Review.zip"
python3 -B Tools/GBA07B/check.py "$in/GBA07A_Special_Review.zip" Builds/G06/d2g7ba/fixture
```

Use a new output name each time. Only the fourth argument enables the 07B adapter. It uses the existing semantic names, with a separate six-sprite lookup for spell pictures, slot contents, rune symbols and the legacy Rocket projectile. Decorative mode and gift icons retain their old art. No changes to activation, costs, collisions, audio, particle counts or board generation. Any invalid slot disables the set. The 512 square PNGs are unchanged, including the 37 px inset. Generated resources are stashed outside the disposable Guest at exit.

Install Guest in the isolated 16 KiB Android emulator on port 5586 and dismiss immersive help. Run device.sh via Bash in an empty private capture directory. It resets only the emulator Guest and never selects USB. Pass that evidence directory as the final check.py argument. The three spellFixture cases use controlled inventory on emulator stage 7. These cases verify rendering separately from the two unmodified replay runs.

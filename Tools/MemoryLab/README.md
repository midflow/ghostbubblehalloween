# Internal Android controls

These binaries auto-load the legacy Rescue 1 board for three scripted launches. Do not distribute them or use them as the player build. Both hosts use Guest SDKs, the QA signer, an in-memory progress profile, seed 1729, width 720 and the same launcher coordinates. Only disposable copies are changed. No unlock bypass, simulated result, store initialization request or saved render preference. VillageImport still validates private packs in Development. Non-development excludes the three restricted directories entirely. Both controls select the original presentation at runtime. Packaging and stripping can still differ. The controlled delta includes all those differences.

Use the local art setup from README. Set UNITY_EDITOR to 6000.3.28f1, ANDROID_HOME and the bundled JAVA_HOME. From repo root run:

    bash Tools/MemoryLab/Build.sh Builds/PlayCheck.<verified> Builds/<fresh>
    python3 -B -m unittest discover -s Tools/MemoryLab -p 'Test*.py'

Verify each package and signer with Tools/PlayIntegration/CheckClient.py against the known installed QA APK. Keep the original APK and a private snapshot of the QA files. Never uninstall, clear physical data or use a production signature. Install in place only on an available QA device. Launch UnityPlayerActivity and immediately start:

    python3 -Bu Tools/MemoryLab/Observe.py Builds/<fresh>/dev-run

Use --gbqa only for disposable GBQA on emulator-5582. Record the observed API and debug flag. Preserve failed cases outside Git. Alternate order across cold launches and keep failed Vulkan initialization separate. Restore the original APK and compare files after testing. No input injection is needed.

    python3 -B Tools/MemoryLab/Compare.py DIR_DEV DIR_REL DIR_REL_REPEAT DIR_DEV_REPEAT
    python3 -B Tools/MemoryLab/AdDelta.py PATH_TO_AD_TRACE.csv ...

Compare verifies hashes and resolution before interpreting PSS. Each run has one menu, one board, three shot and six settled samples. No averaging across devices or matching on elapsed time alone. Compare native and graphics from the same samples. Android private dirty bytes and Unity reservation counters are not additive. Only a debuggable control permits run-as. Observe groups smaps counters in memory, omitting addresses, filenames and mapping paths from evidence. Do not infer allocator ownership from unnamed regions. AdDelta keeps old phone point samples separate from callback-timed preview traces. The final sample in a legacy capture need not represent post-dismissal recovery.

## Image quality controls

Run `python3 -B Tools/MemoryLab/ExtraControls.py Builds/<fresh>` on the same idle disposable pair after the earlier builds finish. The visual Development player uses the existing VillageArt.cs without the diagnostic fallback. The native non-development player keeps the original board presentation at full resolution. No restricted images may exist in its staged pack directories. Unity can recreate empty directories from .meta files.

Launch the original Development control and the visual Development control with `--es unity '-qaRenderNative'` to compare them against gles.apk. Launch visual.apk without that argument for the same 720 probe as dev.apk and rel.apk. Record actual render dimensions and API from GB_MEM. Never pair different APIs to estimate development overhead. Run Compare.py separately for each render size and check every board hash before comparing. Only compare native to 720 as different resolution scenarios. Do not treat a visual Development delta as a measured Release result.

For a strictly matched Development and Release pair, run `python3 -B Tools/MemoryLab/Pair.py DEV_DIR RELEASE_DIR`. Both inputs must be the same presentation control. The script verifies board, runtime API, dimensions, and development flags and computes differences before rounding. Keep the APK provenance separately to distinguish the internal art control from the legacy one. Vulkan-only initialization failures on emulators do not establish phone compatibility. Confirm the actual device log.

### Compact GLES3 trial

From a disposable pair staged as above, build with
`python3 -B Tools/MemoryLab/Compact.py Builds/<pair> rel` and repeat with
`dev`. The first output is compact.apk (native, original presentation).
The second is pretty.apk (internal art, launch with -qaRenderNative).
Compare with gles.apk and visual.apk respectively from ExtraControls.py.
Use the same native launch argument for visual.apk. Keep hashes, stages,
thermal readings and paired screenshots. Do not mix Development and Release
when calculating savings.

For a playable Development build use the fresh SDK host printed by
Tools/PlayIntegration/CheckPlay.sh with --guest-apk. After it exits run
`python3 -B Tools/MemoryLab/Compact.py Builds/PlayCheck.<id> guest`.
Audit compact.apk with AuditGuest and CheckClient before device use. This
entry excludes MemoryControl and preserves the player's resolution setting.
Use -qaRenderNative for a temporary native probe on a previously capped phone.

The trial changes [Android blit](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AndroidBlitType.html)
from Always to Never, IL2CPP generation from OptimizeSpeed to OptimizeSize,
and the initial staging buffer from persistent 16 to nonpersistent 4 MiB.
Quality presets, textures, depth/stencil, anti-aliasing and UI scale are unchanged.
This combination needs frame pacing and restart tests before wider use.
No individual switch is credited with the entire measured difference.

### Native and SDK isolation

Use the audited, idle Development Guest Gradle export created by the compact
profile above. Use a MemoryControl host for scripted probes and a PlayCheck
Guest without MemoryControl for a playable APK. Never ship the scripted
controls. Set UNITY_ANDROID_PLAYER to the AndroidPlayer directory bundled
with Unity 6000.3.28f1 and JAVA_HOME to its OpenJDK directory.

    bash Tools/MemoryLab/BuildFootprint.sh Builds/<host> Builds/<fresh> Builds/<previous>.apk --native

With no switch this rebuilds the same debug payload from a clean Gradle tree.
Use that control before comparing one or more switches.

* --native sets seven Unity block sizes in the copied boot configuration.
  Compare anonymous pages as well as Native Heap. A reduction in reserved
  blocks need not produce an equal PSS reduction.
* --lazy tests [on-demand WorkManager initialization](https://developer.android.com/develop/background-work/background-tasks/persistent/configuration/custom-configuration)
  with the existing resolved WorkManager 2.7.0. It keeps the ad provider and
  other AndroidX Startup initializers. Verify dependent SDK flows before adoption.
* --shrink tests R8 shrinking only in the debug build type. Keep JNI bridges
  and SDK entry points. Debug mode disables optimization and obfuscation.
  A smaller DEX does not itself prove a lower resident footprint.

Use Observe.py on the phone. For each folder named NAME-native keep the
corresponding NAME.apk in the report root. Pass completed sample paths to
`python3 -B Tools/MemoryLab/FootprintReport.py ROOT PATH...`. Only plain.apk
is reserved for the deliberately separate offline build. All other variants
must have identical Unity libraries and data except boot.config. Compare
matching replay states, device and thermal status. The last smaps groups
overlap Android accounting categories and must not be added to total PSS.

## Rewarded video without Unity

Use the SDK and JDK configuration above. RewardProbe builds an Android-only, QA-signed control
from the same GuestAds.java, Google sample IDs and Guest.gradle dependencies as Guest QA.
It has no Play account, purchase, Unity runtime or saved reward. Never distribute it.
Use a fresh folder under Builds and do not overwrite any installed package.

    python3 -B Tools/MemoryLab/RewardProbe/build.py "$PWD/Builds/ad-control"
    python3 -B -m unittest discover -s Tools/MemoryLab/RewardProbe -p 'Test*.py'

On a dedicated USB device, verify that com.midflow.ghostbubble.adprobe is absent. Verify
the built APK, install it without replacement and launch com.midflow.qa.Probe explicitly.
Tap Check consent. If the SDK reports permitted, run the following from the checkout.

    python3 -B Tools/MemoryLab/RewardProbe/observe.py Builds/control-cold
    python3 -B Tools/MemoryLab/RewardProbe/report.py Builds/control-cold

Wait at least four seconds after sampling starts before pressing Play sample. Close only the
test overlay after the earned event. Remain in the app for at least 30 seconds. Repeat to
a new path for the warm case. Observe with --guest for the QA package's Test ads panel.
Never send input to another package. Do not use on the Play build. The recorder only reads
timestamps, app counters, sample events and counts of named SurfaceViews. Zero visible
SurfaceViews does not rule out other GPU buffers. Each report needs a full, ordered
lifecycle. Compare video, end card, device, resolution and engine separately.
Remove only this temporary control after matching its installed APK hash and retaining traces.

Run PlayIntegration tests with JAVA_HOME pointing to the Unity JDK. TestPrivacyCallbacks
executes the bridge methods on the host with SDK doubles. This does not attest a real
consent decision or a published message.

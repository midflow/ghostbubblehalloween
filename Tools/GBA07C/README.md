# Original UI evidence

Use only the disposable Original Guest host at Builds/G05/clean/Builds/G04/sdk. Keep private inputs outside Git. Use Unity 6000.3.28f1 Android. Create Builds/G07C (D below). Copy OriginalAudit.cs and FrameAudit.cs into the host Assets/SweetHalloween/Editor. Back up its CampaignSmokeCheck.cs. Before the Village/Page lookup after camera.Render insert `FrameAudit.Dump(camera,target,scene,safe);`.

* Set G07_REPORT to absolute D/Unity.txt. Run Unity -batchmode -quit -projectPath HOST -buildTarget Android -executeMethod OriginalAudit.Run.
* Create D/frames and set G07_FRAMES to its absolute path. Run Unity -batchmode -projectPath HOST -buildTarget Android -executeMethod CampaignSmokeCheck.Run -campaignSeed 1729. Repeat with D/extra after replacing the size and safe dimensions 720×1280 and 800×1280 with 1080×2400 and 960×1280 respectively. Restore the backup byte for byte and remove only the two probes and their generated metas.
* Verify captures show Original, inspect TSV for private identifiers. With private archives and evidence specified by extract.py available, run python3 -B Tools/GBA07C/extract.py then python3 -B Tools/GBA07C/verify.py from root with PyYAML and Pillow. Both require fresh outputs. Keep the archive private.
* Enabled is a renderer flag. Bounds precede clipping. A hierarchy may repeat for cloned objects. Use frame and TSV line to distinguish instances. A source match proves assignment only. Overlays label the first enabled in-frame example per matched source. Static candidates require separate confirmation.

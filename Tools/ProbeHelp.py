"""Inject funded UI fixtures into a disposable Play Mode test host. No device grants."""
from pathlib import Path
import os,sys,subprocess,shutil
from ProbePractice import inject, require

def run(out):
    require(out.is_relative_to(Path('Builds').resolve()),'Use Builds')
    out.mkdir()
    host = out/'host'
    for folder in ('Assets','Packages','ProjectSettings'):
        shutil.copytree(folder,host/folder)
    smoke = host/'Assets/SweetHalloween/Editor/CampaignSmokeCheck.cs'
    inject(smoke,'        "ReducedMotion",','        "ReducedMotion", "Village.Companion", "Language",')
    inject(smoke,'        var first = launcher.Busy;\n        var second = reserve.Busy;','''        if (Grid.waitForAnim || controller.creatorBall.Moving || controller.Session.Phase != ShotPhase.Ready)
            return false;
        CheckFundedHelp(controller);
        var first = launcher.Busy;
        var second = reserve.Busy;''')
    inject(smoke,'    private static bool TryCheckPlayingControls', '''    private static void CheckFundedHelp(mainscript game)
    {
        var progress = GhostBubble.Progress.Current;
        int originalSlots = game.Specials.Save();
        int originalEnergy = progress.energy;
        int originalMask = progress.albumMask;
        int previousCompanion = GhostBubble.Progress.Companion;
        float originalLimit = LevelData.LimitAmount;
        int stock = PlayerPrefs.GetInt("FiveBallsBoost");
        void Tap(string caption)
        {
            var buttons = Object.FindFirstObjectByType<VillageScreen>().GetComponentsInChildren<UnityEngine.UI.Button>();
            var button = buttons.SingleOrDefault(b=>b.name==caption && b.IsInteractable());
            Require(button!=null,caption+" unavailable "+string.Join(",",buttons.Select(b=>b.name+"/"+b.IsInteractable())));
            button.onClick.Invoke();
        }
        try
        {
            PlayerPrefs.SetInt("Language",0);
            PlayerPrefs.SetInt("FiveBallsBoost",1);
            Tap("+");
            Tap("Boosters");
            Tap("Add five shots × 1");
            Tap("Cancel");
            Require(PlayerPrefs.GetInt("FiveBallsBoost")==1 && LevelData.LimitAmount==originalLimit,"cancel spent stock");
            Tap("Add five shots × 1");
            Tap("Confirm");
            Require(PlayerPrefs.GetInt("FiveBallsBoost")==0 && LevelData.LimitAmount==originalLimit+5,"wrong booster grant");
            Debug.Log("HELP_CHECK confirmed exactly one booster after cancellation");
            LevelData.LimitAmount = originalLimit;
            progress.albumMask = 3;
            progress.energy = GhostBubble.Progress.MagicCost;
            Require(GhostBubble.Progress.Select(1) && !GhostBubble.Progress.Select(2),"invalid companion");
            Tap("+");
            Tap("Confirm spell");
            Require(progress.energy==0 && game.Specials[0]==GhostBubble.Profile.Spell(1) &&
                progress.session.effects==game.Specials.Save() && Time.timeScale>0,"charge not checkpointed");
            Debug.Log("HELP_CHECK selected Luna, rejected locked companion, charged once and saved the spell");
        }
        finally
        {
            game.Specials.Restore(originalSlots);
            progress.energy = originalEnergy;
            progress.albumMask = originalMask;
            GhostBubble.Progress.Select(previousCompanion);
            LevelData.LimitAmount = originalLimit;
            PlayerPrefs.SetInt("FiveBallsBoost",stock);
            InitScript.Instance.ReloadBoosts();
        }
    }

    private static bool TryCheckPlayingControls''')
    log = out/'help.log'
    with (out/'help.stdout').open('w') as stream:
        result = subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(host),
            '-buildTarget','Android','-executeMethod','CampaignSmokeCheck.Run','-campaignSeed','1729',
            '-logFile',str(log)],stdout=stream,stderr=subprocess.STDOUT)
    (out/'help.exit').write_text(str(result.returncode))
    result.check_returncode()
    lines = [s for s in log.read_text(errors='replace').splitlines() if s.startswith(('HELP_CHECK ','CAMPAIGN_SMOKE result='))]
    require(len(lines)==3 and lines[-1]=='CAMPAIGN_SMOKE result=0','Incomplete help checks')
    (out/'help.txt').write_text('\n'.join(lines)+'\n')
    print(*lines,sep='\n')

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve())

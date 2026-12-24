#if GB_QA05
using System;
using UnityEngine;

// Copied only to the separate QA player, never to the production project.
public sealed partial class VillageScreen
{
    static int qaTarget;
    void QueueCampaign(int id)
    {
        if(loading || id<1 || id>LevelData.CampaignLength) return;
        qaTarget=requestedLevel=id;
        Go("map");
    }

    System.Collections.IEnumerator StartQaLevel()
    {
        int target=qaTarget;
        qaTarget=0;
        yield return null; // InitScript lives on the legacy map.
        if(!this || loading || !InitScriptName.InitScript.Instance) yield break;
        Launch(target);
    }

    System.Collections.IEnumerator InspectStage()
    {
        int level=CupProbe.Stage;
        CupProbe.Stage=0;
        yield return new WaitForSecondsRealtime(.6f);
        QueueCampaign(level);
    }
    void QaGuide()
    {
        if(Application.identifier!="com.midflow.ghostbubble.qa") return;
        Gallery("QA • Playtest",Build);
        Label(dialog,L("Local test profile • Campaign shortcuts","Hồ sơ thử • Chọn màn nhanh"),0,451,25,700);
        int[] levels={7,8,11,14,15,32,33,37,38,41,48,53,99,100,101,120,135,149,150};
        for(int i=0;i<levels.Length;i++)
        {
            int id=levels[i];
            ActionButton(dialog,id.ToString(),(i%5-2)*141,357-i/5*99,132,()=>QueueCampaign(id),h:88);
        }
        string[] labels={"Rescue 4","Precision 5","Boss 3","Wave 1","Time 1","Clear 1","Survival"};
        for(int i=0;i<labels.Length;i++)
        {
            var mode=(ChallengeMode)(i+1);
            int stage=new[]{4,5,3,1,1,1,1}[i];
            ActionButton(dialog,labels[i],(i%3-1)*231,-64-i/3*99,222,()=>StartMode(mode,stage),h:88);
        }
        ActionButton(dialog,L("Service previews","Mô phỏng dịch vụ"),0,-420,570,QaCases,h:104);
    }

    void QaCases()
    {
        Gallery("QA • UI",QaGuide);
        string[] states={"connecting","deferred","cancelled","disconnected","confirmed"};
        for(int i=0;i<states.Length;i++)
        {
            string key=states[i];
            ActionButton(dialog,key,0,378-i*102,520,()=>{
                Modal("QA • Play");
                backAction=QaCases;
                var status=Label(dialog,"",0,226,25,536);
                PaintOrderStatus(status,key);
                Label(dialog,L("Simulation • No purchase","Mô phỏng • Không mua hàng"),0,0,27,555,Gold);
                ActionButton(dialog,L("Back","Quay lại"),0,-240,440,QaCases);
            },h:93);
        }
        ActionButton(dialog,"Theme • missing",0,-174,530,()=>StartCoroutine(ApplyTheme("missing-qa")),h:93);
        ActionButton(dialog,"Album • empty",0,-287,530,()=>AlbumCards(0),h:93);
    }
}
#endif

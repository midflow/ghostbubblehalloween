using System;
using System.Linq;
using UnityEngine;

public static class ThemeChecks
{
    static void Require(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        Require(Application.dataPath.EndsWith("/Builds/G04/sdk/Assets"),"QA host required");
        string[] ids={"classic","halloween","lunar_new_year","original"};
        Require(AdventureArt.Themes.SequenceEqual(ids),"ID compatibility");
        foreach(var id in ids)
        {
            Require(AdventureArt.ResolvePreference(id)==id,"migration "+id);
            foreach(var key in new[]{"bg_menu","bg_gameplay","thumbnail","shooter","boo_happy"})
                if(id!="original") Require(AdventureArt.Optional(key,id),key);
        }
        foreach(string invalid in new string[]{null,"","0","invalid","christmas"})
            Require(AdventureArt.ResolvePreference(invalid)=="original","default "+invalid);
        Require(!AdventureArt.Optional("cup.missing","classic"),"optional missing");
        foreach(var c in new[]{"blue_moon","green_leaf","red_heart","purple_star","yellow_sun"})
        {
            Require(AdventureArt.Optional("assist_bubble_"+c,"shared"),"assist "+c);
            Require(VillageArt.Semantic("bubble_"+c)=="normal."+c.Split('_')[0],"alias "+c);
        }
        int[] lanes={0,0,1,1,2,2,2,3,3,4,4};
        int[] scores={100,500,1000,500,100};
        for(int i=0;i<11*70;i++)
        {
            int lane=lanes[i%11];
            Require(GameSession.CupLane(i)==lane,"lane "+i);
            Require(GameSession.DropScore(i,0)==scores[lane],"base "+i);
            Require(GameSession.DropScore(i,6)==2*scores[lane]+75,"combo "+i);
        }
        Debug.Log("GB06_CHECKS themes=4 invalid=5 assist=5 grid=770 combo=770 PASS");
    }
}

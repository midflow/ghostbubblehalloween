// Editor-only adapter. Copied exclusively into the disposable study host.
// Preserve target and bank count, never search on a player's phone.
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using GhostBubble.Campaign;
using UnityEngine;

internal static class PortraitTrace
{
    public static Vector2 Project(mainscript game,GameObject loaded,int turn,string row,out int predicted,out int walls)
    {
        var cols=row.Split(',');
        int angle=int.Parse(cols[0]),mask=int.Parse(cols[2]),target=int.Parse(cols[5]),banks=int.Parse(cols[6]);
        var size=File.ReadAllText("screen.txt").Split(' ').Select(int.Parse).ToArray();
        int w=size[0],h=size[1];
        var origin=(Vector2)loaded.transform.position;
        var cam=Camera.main;
        float ppu=h/(2*cam.orthographicSize);
        var muzzle=new Vector2(w*.5f,h*.5f)+(origin-(Vector2)cam.transform.position)*ppu;
        // Touch endpoints are whole pixels. Use actual endpoints in the physics probe.
        var pixels=new List<Vector2Int>();
        var rays=new List<Vector2>();
        var angles=new List<float>();
        for(int step=-200;step<=200;step++)
        {
            float a=angle+step*.1f;
            if(Mathf.Abs(a)>68) continue;
            var v=new Vector2(Mathf.Sin(a*Mathf.Deg2Rad),Mathf.Cos(a*Mathf.Deg2Rad));
            float length=Mathf.Min(w*.78f,(w*.5f-Mathf.Abs(muzzle.x-w*.5f)-w*.09f)/Mathf.Max(.01f,Mathf.Abs(v.x)),
                (h*.82f-muzzle.y)/v.y);
            var point=Vector2Int.RoundToInt(muzzle+v*length);
            if(pixels.Count!=0 && pixels.Last()==point) continue;
            pixels.Add(point);
            Vector2 delta=(Vector2)point-muzzle;
            rays.Add(origin+delta/ppu);
            angles.Add(Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg);
        }
        var paths=ShotProbe.Scan(game,loaded,rays);
        int Cell(int i)=>mask==0 ? paths[i].cell : paths[i].hit;
        int Banks(int i)=>mask==0 ? paths[i].banks : paths[i].specialBanks;
        bool Same(int i)=>Cell(i)==target && Banks(i)==banks && (banks==0 || Math.Sign(angles[i])==Math.Sign(angle));
        int closest=-1,choice=-1;
        float best=float.NegativeInfinity,margin=0;
        for(int i=0;i<paths.Count;i++)
        {
            if(closest<0 || Mathf.Abs(angles[i]-angle)<Mathf.Abs(angles[closest]-angle)) closest=i;
            if(!Same(i)) continue;
            int lo=i,hi=i;
            while(lo>0 && Same(lo-1)) lo--;
            while(hi+1<paths.Count && Same(hi+1)) hi++;
            float clearance=Mathf.Min(angles[hi]-angles[i],angles[i]-angles[lo]);
            float score=Mathf.Min(2f,clearance)-.04f*Mathf.Abs(angles[i]-angle);
            if(score<=best) continue;
            best=score;
            margin=clearance;
            choice=i;
        }
        if(choice<0 || margin<.25f) throw new InvalidDataException($"No robust portrait ray for {turn} at {angle} targeting {target}/{banks}");
        predicted=Cell(choice);
        walls=Banks(choice);
        var pt=pixels[choice];
        Debug.Log(FormattableString.Invariant($"PORTRAIT {turn},{angle},{Cell(closest)},{angles[choice]:F4},{margin:F3},{pt.x},{h-pt.y},{muzzle.x:F3},{h-muzzle.y:F3},{ppu:F4},{game.TopBorder.transform.position.y-origin.y:F5}"));
        return rays[choice];
    }
}

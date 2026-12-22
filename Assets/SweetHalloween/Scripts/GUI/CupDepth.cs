using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A visual lane, independent of GameSession's column and score ownership.
public sealed class CupDepth : MonoBehaviour
{
    Camera world,ui;
    RectTransform root,boosters,swap;
    SpriteRenderer gun;
    bool dirty;
    readonly Vector3[] corners=new Vector3[4];
    SeasonSkin.Profile layout;
    int lane;
    Image plate;
    Image glow;
    float remaining;
    readonly List<Image> pool=new();
    public Vector3 MouthWorld {get;private set;}
    public Vector3 CatchWorld {get;private set;}
    public int ActiveDrops {get;private set;}

    Image Layer(string slot,Sprite sprite,float y,float w,float h)
    {
        var image=new GameObject(slot,typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(root,false);
        image.raycastTarget=false;
        image.preserveAspect=true;
        image.sprite=sprite;
        image.rectTransform.sizeDelta=new Vector2(w,h);
        image.rectTransform.anchoredPosition=Vector2.up*y;
        return image;
    }
    public void Install(Camera cam,int index,SeasonSkin.Set skin)
    {
        lane=index;
        world=cam;
        layout=skin.Data;
        root=(RectTransform)transform;
        var canvas=GetComponentInParent<Canvas>().rootCanvas;
        ui=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera ?? world;
        var back=skin.Images["cup.back"];
        float size=120;
        var shadow=SeasonSkin.Find("cup.shadow");
        var contact=Layer("Contact",shadow ? shadow : back,-7,size,17);
        if(!shadow) { contact.preserveAspect=false; contact.color=new Color(0,0,0,.38f); }
        Layer("cup.back",back,40,size,size);
        Layer("cup.front",skin.Images["cup.front"],40,size,size);
        if(SeasonSkin.Find("cup.plate") is Sprite frame)
        {
            plate=Layer("Plate",frame,0,122,55);
            plate.type=Image.Type.Sliced;
        }
        glow=Layer("Highlight",SeasonSkin.Find("cup.glow") ?? back,40,size,size);
        glow.color=skin.Accent;
        glow.enabled=false;
    }
    public void Fit(SpriteRenderer launcher,RectTransform bar,RectTransform swapArea)
    {
        gun=launcher;
        boosters=bar;
        swap=swapArea;
        dirty=true;
    }
    float Edge(RectTransform area,int index)
    {
        area.GetWorldCorners(corners);
        return RectTransformUtility.WorldToScreenPoint(ui,corners[index]).y;
    }
    public static Vector2 Band(float lower,float upper,float requested)
    {
        // Reserve the complete front, caption and contact shadow (bounds -16..100).
        float size=Mathf.Min(requested,Mathf.Max(1,upper-lower)*.92f);
        return new Vector2((lower+upper)*.5f-size*(42f/120),size);
    }
    void Place()
    {
        var parent=(RectTransform)root.parent;
        var safe=Screen.safeArea;
        float span=Mathf.Min(safe.width,Screen.height*9f/16);
        float x=safe.center.x+(layout.lanes[lane]-.5f)*span;
        if(!gun || !boosters) return;
        float lower=Mathf.Max(safe.yMin,Edge(boosters,2));
        float upper=world.WorldToScreenPoint(gun.bounds.min).y;
        if(swap) upper=Mathf.Min(upper,Edge(swap,0));
        Vector2 band=Band(lower,upper,span*layout.width);
        float y=band.x;
        float width=band.y;
        Vector2 Local(float px)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(px,y),ui,out var v);
            return v;
        }
        var origin=Local(x);
        root.localPosition=origin;
        root.localScale=Vector3.one*((Local(x+width)-origin).magnitude/120);
        Vector3 At(float fraction) => world.ScreenToWorldPoint(new Vector3(x,y+width*(100f/120-fraction),-world.transform.position.z));
        MouthWorld=At(layout.mouth);
        CatchWorld=At(layout.depth);
    }
    public Vector3 Path(Vector3 legacy,float t)
    {
        var target=Vector3.Lerp(MouthWorld,CatchWorld,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,t)));
        target.z=legacy.z;
        return Vector3.Lerp(legacy,target,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.82f,t)));
    }
    public Image Rent(SpriteRenderer source)
    {
        if(!source || !source.sprite) return null;
        Image ghost=null;
        foreach(var item in pool) if(!item.enabled) { ghost=item; break; }
        if(!ghost)
        {
            if(pool.Count>=24) return null;
            ghost=Layer("Drop",source.sprite,0,1,1);
            ghost.transform.SetSiblingIndex(2);
            pool.Add(ghost);
        }
        ghost.sprite=source.sprite;
        ghost.color=source.color;
        ghost.enabled=true;
        float radius=source.bounds.size.x*.5f;
        var p=source.transform.position;
        ghost.rectTransform.sizeDelta=Vector2.one*(Local(p+Vector3.right*radius)-Local(p-Vector3.right*radius)).magnitude;
        foreach(var r in source.GetComponentsInChildren<Renderer>()) r.enabled=false;
        ActiveDrops++;
        return ghost;
    }
    Vector2 Local(Vector3 v)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,world.WorldToScreenPoint(v),ui,out var xy);
        return xy;
    }
    public void Project(Image ghost,Vector3 p) => ghost.rectTransform.anchoredPosition=Local(p);
    public void Return(Image item)
    {
        if(item.enabled) ActiveDrops--;
        item.enabled=false;
        item.sprite=null;
    }
    public void ResetDrops()
    {
        foreach(var item in pool) Return(item);
        remaining=0;
        glow.enabled=false;
    }
    public void Pulse()
    {
        remaining=PlayerPrefs.GetInt("ReducedMotion")==1 ? 0 : .21f;
        glow.enabled=remaining>0;
    }
    int width,height;
    Rect safe;
    void LateUpdate()
    {
        if(dirty || width!=Screen.width || height!=Screen.height || safe!=Screen.safeArea)
        {
            dirty=false;
            safe=Screen.safeArea;
            width=Screen.width;
            height=Screen.height;
            Place();
        }
        if(remaining<=0) return;
        remaining-=Time.deltaTime;
        var c=glow.color;
        c.a=Mathf.Max(0,remaining*1.45f);
        glow.color=c;
        glow.enabled=remaining>0;
    }
}

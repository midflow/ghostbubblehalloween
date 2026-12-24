using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// No game timers or inventory callbacks. One fixed UI pool per scene.
public sealed class AdventureFx : MonoBehaviour
{
    [Serializable] class Spec { public Event[] events; public Combo[] combos; }
    [Serializable] class Event { public string id,texture; public int timing_ms,max_particles; }
    [Serializable] class Combo { public string[] pair; public string lead,accent; }
    class Flash
    {
        public Color tint;
        public Image image;
        public Vector2 anchor,drift;
        public float age,duration,size;
        public bool ui,still;
    }
    static AdventureFx current;
    readonly Dictionary<string,Event> events=new();
    readonly Flash[] pool=new Flash[40];
    Combo[] pairs;
    RectTransform root;
    Camera world;
    float trailTime, nextCue;
    // Additional UI and warning cues share a short cooldown with each other.
    public static void Cue(AudioClip clip)
    {
        var sound=SoundBase.Instance;
        if(!current || !clip || !sound || !InitScriptName.InitScript.sound ||
            Time.unscaledTime<current.nextCue) return;
        var source=sound.GetComponent<AudioSource>();
        if(!source || source.mute || !source.isActiveAndEnabled) return;
        current.nextCue=Time.unscaledTime+.32f;
        source.PlayOneShot(clip,.37f);
    }
    static string SeasonAccent(string id)
    {
        if (id!="season_transition" && id!="victory") return null;
        return AdventureArt.Current switch
        {
            "halloween"=>"vfx_halloween_ghost_wisp",
            "lunar_new_year"=>id=="victory"?"vfx_lunar_firework_spark":"vfx_lunar_blossom_petal",
            _=>"vfx_classic_magic_dust"
        };
    }
    int cursor, castCursor;
    // Keep up to three six-particle bursts visible through dense pop notifications.
    const int CastCapacity=18;
#if UNITY_EDITOR
    public static int ActiveCastParticles
    {
        get
        {
            if(!current) return 0;
            int count=0;
            for(int i=0;i<CastCapacity;i++)
            {
                var image=current.pool[i].image;
                if(image.isActiveAndEnabled && image.sprite && image.color.a>0 && !image.raycastTarget) count++;
            }
            return count;
        }
    }
#endif

    public static void Mount(RectTransform owner,Camera camera)
    {
        var data=Resources.Load<TextAsset>("Adventure/VFX_SPEC");
        if(!data) return;
        var spec=JsonUtility.FromJson<Spec>(data.text);
        var fx=owner.gameObject.AddComponent<AdventureFx>();
        fx.root=owner;
        fx.world=camera;
        fx.pairs=spec.combos;
        foreach(var e in spec.events)
        {
            e.texture=System.IO.Path.GetFileNameWithoutExtension(e.texture).Replace("gba_shared_","");
            fx.events[e.id]=e;
        }
        for(int i=0;i<fx.pool.Length;i++)
        {
            var image=new GameObject("Spark",typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(owner,false);
            image.raycastTarget=false;
            image.enabled=false;
            image.preserveAspect=true;
            fx.pool[i]=new Flash{image=image};
        }
        current=fx;
    }
    public static void ResetPool()
    {
        if(!current) return;
        foreach(var f in current.pool) { f.image.enabled=false; f.image.sprite=null; }
        current.trailTime=0;
    }
    void OnDestroy(){if(current==this) current=null;}
    public static void Accent(string id,Vector2 position)
    {
        if(!current) return;
        var sound=SoundBase.Instance;
        if(sound) Cue(id switch
        {
            "boss_hit"=>sound.hit, "armor_break"=>sound.spark,
            "chest_opening" or "coin_collection" or "gem_collection"=>sound.coins,
            "season_transition"=>sound.scoringStar,
            _=>null
        });
        current.Emit(id,position,true);
    }
    public static void At(string id,Vector3 position)
    {
        if(!current || Time.timeScale==0) return;
        var pos=current.world.WorldToScreenPoint(position);
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(current.root,pos,current.uiCamera,out var local))
            current.Emit(id,local,false);
    }
    Camera uiCamera;
    void Awake()
    {
        var canvas=GetComponentInParent<Canvas>();
        if(canvas.renderMode!=RenderMode.ScreenSpaceOverlay) uiCamera=canvas.worldCamera;
    }
    public static bool Cast(Vector3 origin,SpecialKind first,SpecialKind second)
    {
        if(!current) return false;
        var a=VillageArt.Special(first);
        if(second==SpecialKind.None) { At(a,origin);return true; }
        var b=VillageArt.Special(second);
        foreach(var pair in current.pairs)
        {
            if(!(a=="special_"+pair.pair[0] && b=="special_"+pair.pair[1] ||
                 a=="special_"+pair.pair[1] && b=="special_"+pair.pair[0])) continue;
            At("special_"+pair.lead,origin);
            if(!string.IsNullOrEmpty(pair.accent)) At("special_"+pair.accent,origin);
            At("combo_explosion",origin);
            return true;
        }
        return false;
    }
    void Emit(string id,Vector2 where,bool ui)
    {
        if(id==null || !events.TryGetValue(id,out var e)) return;
        bool reduced=PlayerPrefs.GetInt("ReducedMotion")==1;
        string semantic=id switch { "bubble_pop"=>"pop","victory"=>"victory","defeat"=>"defeat",
            "season_transition"=>"ambient",_=>"vfx."+id };
        var sprite=AdventureArt.Optional(semantic) ?? AdventureArt.Get(e.texture);
        if(!sprite) return;
        int n=reduced||id=="shooting_trail"?1:Mathf.Min(e.max_particles,id=="bubble_pop"?3:6);
        bool cast=id=="combo_explosion" || id.StartsWith("special_",StringComparison.Ordinal);
        var accent=n>1 ? AdventureArt.Get(SeasonAccent(id)) : null;
        for(int i=0;i<n;i++)
        {
            var f=pool[cast?castCursor:CastCapacity+cursor];
            if(cast) castCursor=(castCursor+1)%CastCapacity;
            else cursor=(cursor+1)%(pool.Length-CastCapacity);
            float angle=i*2.4f;
            f.tint=SeasonSkin.Active!=null && (cast || id=="bubble_pop") ?
                Color.Lerp(Color.white,SeasonSkin.Active.Accent,.35f) : Color.white;
            f.anchor=where;
            f.drift=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(i==0?0:ui?125:58);
            f.age=0;
            f.duration=reduced?.28f:Mathf.Max(.12f,e.timing_ms*.001f);
            f.size=id=="shooting_trail"?28:i==0?(ui?148:id=="bubble_pop"?73:128):46;
            f.ui=ui;
            f.still=reduced;
            f.image.sprite=i>0 && accent ? accent : sprite;
            f.image.transform.SetAsLastSibling();
            f.image.enabled=true;
            Draw(f);
        }
    }
    static void Draw(Flash f)
    {
        float t=Mathf.Clamp01(f.age/f.duration);
        f.image.rectTransform.anchoredPosition=f.anchor+(f.still?Vector2.zero:f.drift*(1-Mathf.Pow(1-t,3)));
        f.image.rectTransform.sizeDelta=Vector2.one*f.size*(f.still?.6f:.55f+t);
        f.image.color=new Color(f.tint.r,f.tint.g,f.tint.b,(1-t)*(f.still?.45f:.7f));
    }
    void Update()
    {
        var game=mainscript.Instance;
        if(game && game.newBall && game.Session.Phase==ShotPhase.Shooting && Time.time>trailTime && PlayerPrefs.GetInt("ReducedMotion")==0)
        {
            At("shooting_trail",game.newBall.transform.position);
            trailTime=Time.time+.07f;
        }
        foreach(var f in pool)
        {
            if(!f.image.enabled) continue;
            f.age+=f.ui?Time.unscaledDeltaTime:Time.deltaTime;
            if(f.age>=f.duration) {f.image.enabled=false; f.image.sprite=null;}
            else Draw(f);
        }
    }
}

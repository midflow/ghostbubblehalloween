package com.midflow.qa;

import android.app.Activity;
import android.app.ActivityManager;
import android.app.Application;
import android.content.ComponentCallbacks2;
import android.content.res.Configuration;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.FrameLayout;
import java.lang.ref.WeakReference;
import com.google.android.gms.ads.*;
import com.google.android.gms.ads.interstitial.*;
import com.google.android.gms.ads.rewarded.*;
import com.google.android.ump.*;

// One UI-thread owner. Only Google's sample inventory, no production unit input.
public final class GuestAds {
    private static final String TEST="ca-app-pub-3940256099942544/";
    private static final Handler main=new Handler(Looper.getMainLooper());
    private static WeakReference<Activity> owner=new WeakReference<>(null);
    private static ConsentInformation consent;
    private static boolean updated, initializing, initialized, loading, showing;
    private static volatile boolean privacyRequired;
    private static AdView banner;
    private static InterstitialAd interstitial;
    private static long loadedAt;
    private static int generation, consentEpoch;
    // Only IDs cross initialization. Do not hold an Activity or an AdView in the callback.
    private enum Demand { BANNER, BREAK, VIDEO }
    private static volatile String pending="", result="", bannerState="off", fullscreen="idle", sdk="idle";
    private static void event(String name) { android.util.Log.i("GB_SAMPLE",name); }
    private static boolean usable(Activity a) { return a!=null && !a.isFinishing() && !a.isDestroyed(); }
    // This is OS memory pressure, not an estimate of process PSS. Never interrupt a shown ad.
    private static boolean underPressure(Activity a) {
        if (!usable(a)) return false;
        try {
            ActivityManager manager=a.getSystemService(ActivityManager.class);
            if (manager==null) return false;
            ActivityManager.MemoryInfo info=new ActivityManager.MemoryInfo();
            manager.getMemoryInfo(info);
            return info.lowMemory;
        } catch (RuntimeException unsupported) { return false; }
    }
    public static String privacyState() { return privacyRequired ? "required" : "hidden"; }
    public static String sdkState() { return sdk; }
    public static String bannerState() { return bannerState; }
    public static String breakState() { return fullscreen; }
    public static String outcome() { return result; }

    private static void remove() {
        AdView view=banner;
        banner=null;
        if (view==null) return;
        try { view.setAdListener(null); }
        catch (RuntimeException e) { event("banner listener cleanup failed"); }
        try {
            if (view.getParent() instanceof ViewGroup) ((ViewGroup)view.getParent()).removeView(view);
        } catch (RuntimeException e) { event("banner detach failed"); }
        try { view.destroy(); }
        catch (RuntimeException e) { event("banner destroy failed"); return; }
        event("banner released");
    }
    private static void discard() {
        generation++;
        if ("loading".equals(fullscreen)) loading=false;
        interstitial=null;
        fullscreen="idle";
        remove();
        bannerState="off";
    }
    private static void finish(String id,String state) {
        if (id.isEmpty() || !pending.equals(id)) return;
        loading=false;
        event("video "+state);
        result=id+":"+state;
        pending="";
    }
    // Called on the application main thread. Do not cancel a displayed ad or
    // consume its earned callback when the host activity is no longer visible.
    private static void releaseIdleAds(boolean pressure) {
        if (showing) return;
        discard();
        finish(pending,pressure ? "memory" : "cancelled");
        event(pressure ? "owner trim" : "owner hidden");
    }
    private static void bind(Activity a) {
        if (consent==null) {
            consent=UserMessagingPlatform.getConsentInformation(a.getApplicationContext());
            a.getApplication().registerComponentCallbacks(new ComponentCallbacks2(){
                @Override public void onConfigurationChanged(Configuration config) {}
                @Override public void onLowMemory() { releaseIdleAds(true); }
                @Override public void onTrimMemory(int level) {
                    if (level>=TRIM_MEMORY_RUNNING_LOW) releaseIdleAds(level!=TRIM_MEMORY_UI_HIDDEN);
                }
            });
            a.getApplication().registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks(){
                public void onActivityDestroyed(Activity activity) {
                    if (owner.get()!=activity) return;
                    discard();
                    finish(pending,"cancelled");
                    consentEpoch++;
                    if ("checking".equals(sdk) || "privacy".equals(sdk)) blocked();
                    owner.clear();
                    event("owner destroyed");
                }
                public void onActivityPaused(Activity activity) {
                    if (owner.get()!=activity) return;
                    try { if (banner!=null) banner.pause(); }
                    catch (RuntimeException e) { discard(); event("banner pause failed"); }
                    event("owner paused");
                }
                public void onActivityResumed(Activity activity) {
                    if (owner.get()!=activity) return;
                    try { if (banner!=null) banner.resume(); }
                    catch (RuntimeException e) { discard(); event("banner resume failed"); }
                    event("owner resumed");
                }
                public void onActivityCreated(Activity a,Bundle b) {}
                public void onActivityStarted(Activity a) {}
                public void onActivityStopped(Activity a) {}
                public void onActivitySaveInstanceState(Activity a,Bundle b) {}
            });
        }
        if (owner.get()!=a) {
            discard();
            consentEpoch++;
            owner=new WeakReference<>(a);
        }
    }
    private static boolean permitted() { return updated && consent!=null && settled() && consent.canRequestAds(); }
    private static boolean settled() {
        int state=consent.getConsentStatus();
        return state==ConsentInformation.ConsentStatus.OBTAINED ||
            state==ConsentInformation.ConsentStatus.NOT_REQUIRED;
    }
    private static void options() {
        privacyRequired=consent.getPrivacyOptionsRequirementStatus()==ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
    }
    private static volatile String review="idle";
    public static String reviewState() { return review; }

    // Settings can refresh privacy options before the first ad. It must never
    // initialize Mobile Ads or show an ad as a side effect of reviewing privacy.
    public static void reviewPrivacy(Activity a) { refreshPrivacy(a,true); }
    public static void launchPrivacy(Activity a) { refreshPrivacy(a,false); }
    private static void refreshPrivacy(Activity a, boolean interactive) {
        if (interactive) review="waiting";
        a.runOnUiThread(()->{
            if (!usable(a) || loading || showing || initializing || "privacy".equals(sdk)) {
                if (interactive) review="error";
                return;
            }
            try {
                bind(a);
                discard();
                updated=false;
                sdk="checking";
                initializing=true;
                int epoch=++consentEpoch;
                consent.requestConsentInfoUpdate(a,new ConsentRequestParameters.Builder().build(),()->{
                    if (epoch!=consentEpoch) return;
                    initializing=false;
                    options();
                    Activity current=owner.get();
                    if (!usable(current)) { blocked(); return; }
                    if (!interactive) { event("privacy refreshed"); sdk="idle"; return; }
                    if (!current.hasWindowFocus()) { blocked(); return; }
                    if (consent.getConsentStatus()==ConsentInformation.ConsentStatus.REQUIRED) {
                        initializing=true;
                        try {
                            UserMessagingPlatform.loadAndShowConsentFormIfRequired(current,error->{
                                if (epoch!=consentEpoch) return;
                                initializing=false;
                                options();
                                if (error!=null || !settled()) {
                                    blocked(); return;
                                }
                                updated=true;
                                sdk=permitted() ? (initialized ? "ready" : "permitted") : "blocked";
                                review="closed";
                            });
                        } catch (RuntimeException e) { blocked(); }
                    } else if (!settled()) blocked();
                    else if (privacyRequired) privacy(current);
                    else if (consent.getPrivacyOptionsRequirementStatus()==ConsentInformation.PrivacyOptionsRequirementStatus.NOT_REQUIRED) {
                        // A successful review with no form must not strand the shop in "idle".
                        // Only restore eligibility. Opening Settings never requests inventory.
                        updated=true;
                        sdk=permitted() ? (initialized ? "ready" : "permitted") : "blocked";
                        review="none";
                    } else blocked();
                },error->{ if (epoch==consentEpoch) blocked(); });
            } catch (RuntimeException e) { blocked(); }
        });
    }
    public static void privacy(Activity a) {
        a.runOnUiThread(()->{
            if (!privacyRequired || !usable(a) || loading || showing || initializing || "privacy".equals(sdk)) return;
            discard();
            updated=false;
            sdk="privacy";
            int epoch=++consentEpoch;
            try { UserMessagingPlatform.showPrivacyOptionsForm(a,error->{
                if (epoch!=consentEpoch) return;
                options();
                updated=error==null && settled();
                sdk=permitted() ? (initialized ? "ready" : "permitted") : "blocked";
                review=updated ? "closed" : "error";
                event("privacy "+sdk);
            }); } catch (RuntimeException e) { blocked(); }
        });
    }
    private static void blocked() {
        updated=false;
        initializing=false;
        sdk="blocked";
        if ("waiting".equals(review)) review="error";
        event("consent blocked");
    }
    // UMP permission is not a request to allocate the Mobile Ads runtime.
    private static boolean defer(Activity a,Demand demand,String id) {
        if (initialized || !permitted() || owner.get()!=a || !usable(a) || !a.hasWindowFocus()) return false;
        if (initializing) {
            if (demand==Demand.VIDEO) result=id+":failed";
            return true;
        }
        final int ticket=generation;
        initializing=true;
        sdk="starting";
        event("sdk start");
        try {
            MobileAds.initialize(a.getApplicationContext(),status->main.post(()->{
                initializing=false;
                initialized=true;
                sdk=permitted() ? "ready" : "blocked";
                event("sdk "+sdk);
                Activity current=owner.get();
                if (ticket!=generation || !usable(current) || !permitted() || !current.hasWindowFocus()) {
                    if (demand==Demand.VIDEO) result=id+":failed";
                    return;
                }
                switch (demand) {
                    case BANNER: shop(current,true); break;
                    case BREAK: fullscreen="idle"; prepare(current); break;
                    case VIDEO: video(current,id); break;
                }
            }));
        } catch (RuntimeException e) {
            blocked();
            if (demand==Demand.VIDEO) result=id+":failed";
        }
        return true;
    }

    public static void start(Activity a) {
        a.runOnUiThread(()->{
            if (!usable(a) || initializing || showing || "privacy".equals(sdk)) return;
            try {
                bind(a);
                if (permitted()) { sdk=initialized ? "ready" : "permitted"; return; }
                initializing=true;
                sdk="checking";
                event("consent update");
                int epoch=++consentEpoch;
                consent.requestConsentInfoUpdate(a,new ConsentRequestParameters.Builder().build(),()->{
                    if (epoch!=consentEpoch) return;
                    Activity current=owner.get();
                    if (!usable(current)) { blocked(); return; }
                    options();
                    try {
                        UserMessagingPlatform.loadAndShowConsentFormIfRequired(current,error->{
                            if (epoch!=consentEpoch) return;
                            updated=error==null && settled();
                            initializing=false;
                            options();
                            if (!permitted()) { blocked(); return; }
                            sdk=initialized ? "ready" : "permitted";
                            event("consent "+sdk);
                        });
                    } catch (RuntimeException e) { blocked(); }
                },error->{ if (epoch==consentEpoch) { options(); blocked(); } });
            } catch (RuntimeException e) { blocked(); }
        });
    }
    private static boolean available(Activity a) {
        return usable(a) && owner.get()==a && a.hasWindowFocus() && initialized && permitted()
            && !loading && !showing && pending.isEmpty();
    }
    public static void shop(Activity a,boolean show) {
        a.runOnUiThread(()->{
            if (owner.get()!=a) return;
            discard();
            if (!show || underPressure(a) || defer(a,Demand.BANNER,"") || !available(a)) return;
            try {
                bannerState="loading";
                final int ticket=generation;
                final AdView view=new AdView(a);
                banner=view;
                view.setAdSize(AdSize.BANNER);
                view.setAdUnitId(TEST+"6300978111");
                view.setAdListener(new AdListener() {
                    @Override public void onAdLoaded() {
                        if (ticket==generation && banner!=null) { bannerState="ready"; event("banner loaded"); }
                    }
                    @Override public void onAdFailedToLoad(LoadAdError error) {
                        if (ticket==generation && banner!=null) { bannerState="failed"; remove(); }
                    }
                });
                a.addContentView(view,new FrameLayout.LayoutParams(-2,-2,Gravity.BOTTOM|Gravity.CENTER_HORIZONTAL));
                view.loadAd(new AdRequest.Builder().build());
                event("banner requested");
            } catch (RuntimeException e) { bannerState="failed"; remove(); }
        });
    }
    public static void prepare(Activity a) {
        a.runOnUiThread(()->{
            if (underPressure(a)) { discard(); return; }
            if (defer(a,Demand.BREAK,"")) { fullscreen="loading"; return; }
            if (!available(a) || !"idle".equals(fullscreen)) return;
            discard();
            fullscreen="loading";
            loading=true;
            preload(a.getApplicationContext(),generation);
        });
    }
    private static void preload(android.content.Context context,final int ticket) {
        event("interstitial requested");
        try {
            InterstitialAd.load(context,TEST+"1033173712",new AdRequest.Builder().build(),new InterstitialAdLoadCallback(){
                @Override public void onAdLoaded(InterstitialAd ad) {
                    if (ticket!=generation) return;
                    loading=false;
                    if (!usable(owner.get()) || !permitted() || underPressure(owner.get())) { discard(); return; }
                    interstitial=ad;
                    fullscreen="ready";
                    loadedAt=SystemClock.elapsedRealtime();
                    event("interstitial loaded");
                }
                @Override public void onAdFailedToLoad(LoadAdError error) {
                    if (ticket!=generation) return;
                    discard();
                    event("interstitial load failed");
                }
            });
        } catch (RuntimeException e) { loading=false; discard(); }
    }
    public static void atBreak(Activity a) {
        a.runOnUiThread(()->{
            if (owner.get()!=a) return;
            InterstitialAd ad=interstitial;
            discard();
            if (ad==null || !available(a) || underPressure(a) || SystemClock.elapsedRealtime()-loadedAt>3300000) return;
            showing=true;
            ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override public void onAdShowedFullScreenContent() { event("interstitial shown"); }
                @Override public void onAdDismissedFullScreenContent() { showing=false; event("interstitial closed"); }
                @Override public void onAdFailedToShowFullScreenContent(AdError e) { showing=false; event("interstitial failed"); }
            });
            try { ad.show(a); } catch (RuntimeException e) { showing=false; event("interstitial failed"); }
        });
    }
    public static void cancel(Activity a,String id) {
        a.runOnUiThread(()->{
            if (owner.get()!=a) return;
            if (initializing && "starting".equals(sdk)) generation++;
            finish(id,"cancelled");
        });
    }
    public static void video(Activity a,String id) {
        a.runOnUiThread(()->{
            if (underPressure(a)) {
                discard();
                result=id+":memory";
                event("video memory");
                return;
            }
            if (defer(a,Demand.VIDEO,id)) return;
            if (!available(a)) { result=id+":failed"; return; }
            discard();
            pending=id;
            result="";
            loading=true;
            loadVideo(a.getApplicationContext(),id);
        });
    }
    private static void loadVideo(android.content.Context context,String id) {
        event("video requested");
        try {
            RewardedAd.load(context,TEST+"5224354917",new AdRequest.Builder().build(),new RewardedAdLoadCallback(){
                @Override public void onAdFailedToLoad(LoadAdError error) { finish(id,"failed"); }
                @Override public void onAdLoaded(RewardedAd ad) {
                    if (!pending.equals(id)) return;
                    loading=false;
                    Activity current=owner.get();
                    if (!usable(current) || !current.hasWindowFocus() || !permitted()) { finish(id,"cancelled"); return; }
                    if (underPressure(current)) { finish(id,"memory"); return; }
                    event("video loaded");
                    showing=true;
                    ad.setFullScreenContentCallback(new FullScreenContentCallback(){
                        @Override public void onAdShowedFullScreenContent() { event("video shown"); }
                        @Override public void onAdDismissedFullScreenContent() {
                            showing=false;
                            event("video dismissed");
                            finish(id,"closed");
                        }
                        @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                            showing=false;
                            finish(id,"failed");
                        }
                    });
                    try { ad.show(current,item->{ if (item.getAmount()>0) finish(id,"earned"); }); }
                    catch (RuntimeException e) { showing=false; finish(id,"failed"); }
                }
            });
        } catch (RuntimeException e) { finish(id,"failed"); }
    }
}

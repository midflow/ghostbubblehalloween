package com.midflow.qa;

import android.app.Activity;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.FrameLayout;
import com.google.android.gms.ads.*;
import com.google.android.gms.ads.interstitial.*;
import com.google.android.gms.ads.rewarded.*;

// Test inventory only. No mediation, production IDs, or app-provided unit IDs.
public final class GuestAds {
    private static final String TEST="ca-app-pub-3940256099942544/";
    private static AdView banner;
    private static InterstitialAd interstitial;
    private static long loadedAt;
    private static int generation;
    private static volatile String pending="";
    private static volatile String result="";
    private static volatile String bannerState="off";

    private static boolean usable(Activity a) { return !a.isFinishing() && !a.isDestroyed(); }
    private static void remove() {
        if (banner==null) return;
        if (banner.getParent() instanceof ViewGroup) ((ViewGroup)banner.getParent()).removeView(banner);
        banner.destroy();
        event("banner released");
        banner=null;
    }

    public static String bannerState() { return bannerState; }
    public static void shop(Activity a,boolean show) {
        a.runOnUiThread(()->{
            discard();
            remove();
            bannerState="off";
            if (!show || !usable(a)) return;
            try {
                MobileAds.initialize(a,status->{});
                bannerState="loading";
                final AdView view=new AdView(a);
                banner=view;
                view.setAdSize(AdSize.BANNER);
                view.setAdUnitId(TEST+"6300978111");
                view.setAdListener(new AdListener() {
                    @Override public void onAdLoaded() { if (view==banner) bannerState="ready"; }
                    @Override public void onAdFailedToLoad(LoadAdError error) {
                        if (view==banner) { bannerState="failed"; remove(); }
                    }
                });
                a.addContentView(view,new FrameLayout.LayoutParams(-2,-2,Gravity.BOTTOM|Gravity.CENTER_HORIZONTAL));
                view.loadAd(new AdRequest.Builder().build());
                event("banner requested");
            } catch (RuntimeException e) { bannerState="failed"; remove(); }
        });
    }
    // UI thread only. Invalidate late callbacks on navigation or a new format.
    private static void discard() {
        generation++;
        interstitial=null;
        fullscreen="idle";
    }
    public static void prepare(Activity a) {
        a.runOnUiThread(()->{
            if (!usable(a) || !pending.isEmpty() || !"idle".equals(fullscreen)) return;
            remove();
            fullscreen="loading";
            preload(a,++generation);
        });
    }
    private static void preload(Activity a,final int ticket) {
        event("interstitial requested");
        try {
            InterstitialAd.load(a,TEST+"1033173712",new AdRequest.Builder().build(),new InterstitialAdLoadCallback(){
                @Override public void onAdLoaded(InterstitialAd ad) {
                    if (ticket!=generation) return;
                    if (!usable(a)) { discard(); return; }
                    interstitial=ad;
                    fullscreen="ready";
                    loadedAt=android.os.SystemClock.elapsedRealtime();
                }
                @Override public void onAdFailedToLoad(LoadAdError error) { if (ticket==generation) discard(); }
            });
        } catch (RuntimeException e) { if (ticket==generation) discard(); }
    }
    private static volatile String fullscreen="idle";
    public static String breakState() { return fullscreen; }
    private static void event(String name) { android.util.Log.i("GB_SAMPLE",name); }
    public static void atBreak(Activity a) {
        a.runOnUiThread(()->{
            if (!usable(a) || !pending.isEmpty()) return;
            InterstitialAd ad=interstitial;
            discard();
            if (ad==null || !a.hasWindowFocus() || android.os.SystemClock.elapsedRealtime()-loadedAt>3300000) return;
            ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override public void onAdShowedFullScreenContent() { event("interstitial shown"); }
                @Override public void onAdDismissedFullScreenContent() { event("interstitial closed"); }
                @Override public void onAdFailedToShowFullScreenContent(AdError e) { event("interstitial failed"); }
            });
            try { ad.show(a); } catch (RuntimeException ignored) { /* navigation is independent */ }
        });
    }

    private static void finish(String id,String state) {
        if (!pending.equals(id)) return;
        event("video "+state);
        result=id+":"+state;
        pending="";
    }
    public static String outcome() { return result; }
    public static void cancel(Activity a,String id) { a.runOnUiThread(()->finish(id,"cancelled")); }
    public static void video(Activity a,String id) {
        a.runOnUiThread(()->{
            if (!pending.isEmpty() || !usable(a)) return;
            remove();
            discard();
            pending=id;
            result="";
            try {
                MobileAds.initialize(a,status->{});
                RewardedAd.load(a,TEST+"5224354917",new AdRequest.Builder().build(),new RewardedAdLoadCallback(){
                    @Override public void onAdFailedToLoad(LoadAdError error) { finish(id,"failed"); }
                    @Override public void onAdLoaded(RewardedAd ad) {
                        if (!pending.equals(id)) return;
                        if (!usable(a) || !a.hasWindowFocus()) { finish(id,"cancelled"); return; }
                        ad.setFullScreenContentCallback(new FullScreenContentCallback(){
                            @Override public void onAdDismissedFullScreenContent() { finish(id,"closed"); }
                            @Override public void onAdFailedToShowFullScreenContent(AdError error) { finish(id,"failed"); }
                        });
                        try { ad.show(a,item->{ if (item.getAmount()>0) finish(id,"earned"); }); }
                        catch (RuntimeException e) { finish(id,"failed"); }
                    }
                });
            } catch (RuntimeException e) { finish(id,"failed"); }
        });
    }
}

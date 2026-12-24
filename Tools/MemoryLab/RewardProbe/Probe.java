package com.midflow.qa;

import android.app.Activity;
import android.os.Bundle;
import android.widget.Button;

// Deliberately no Unity, billing, profile, persistent rewards or production identifiers.
public final class Probe extends Activity {
    private int sequence;
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        Button video = new Button(this);
        setContentView(video);
        video.setText("QA only • Check consent");
        video.setOnClickListener(v -> {
            String sdk = GuestAds.sdkState();
            if ("ready".equals(sdk) || "permitted".equals(sdk)) {
                GuestAds.video(this, "probe-" + (++sequence));
            } else {
                GuestAds.start(this);
            }
        });
        video.post(new Runnable() {
            public void run() {
                if (isFinishing() || isDestroyed()) return;
                String sdk = GuestAds.sdkState();
                String action = "ready".equals(sdk) || "permitted".equals(sdk)
                    ? "Play sample" : "Check consent";
                String label = "QA only • " + action + "\n" + sdk + " " + GuestAds.outcome();
                if (!label.contentEquals(video.getText())) video.setText(label);
                video.postDelayed(this, 500);
            }
        });
    }
}

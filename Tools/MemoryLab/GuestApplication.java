package com.midflow.qa;

import android.app.Application;
import androidx.work.Configuration;

// AndroidX WorkManager 2.7.0. The first getInstance(context) creates the
// default configuration. No scheduler or SDK is initialized by this class.
public final class GuestApplication extends Application implements Configuration.Provider {
    @Override public Configuration getWorkManagerConfiguration() {
        return new Configuration.Builder().build();
    }
}

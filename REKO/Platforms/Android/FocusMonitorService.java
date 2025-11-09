package com.saes.reko;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.Service;
import android.content.Context;
import android.content.Intent;
import android.os.Build;
import android.os.IBinder;
import android.os.Vibrator;
import android.app.usage.UsageStats;
import android.app.usage.UsageStatsManager;
import java.util.List;
import java.util.SortedMap;
import java.util.TreeMap;
import android.content.Intent;

public class FocusMonitorService extends Service {

    private static final String CHANNEL_ID = "FocusServiceChannel";
    private static final int NOTIFICATION_ID = 1;

    @Override
    public IBinder onBind(Intent intent) {
        return null;
    }

    @Override
    public int onStartCommand(Intent intent, int flags, int startId) {
        createNotificationChannel();
        startForeground(NOTIFICATION_ID, createNotification());
        //startMonitoring();
        return START_STICKY;
    }

    private void createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            NotificationChannel channel = new NotificationChannel(
                CHANNEL_ID,
                "REKO Enfoque",
                NotificationManager.IMPORTANCE_LOW
            );
            NotificationManager manager = getSystemService(NotificationManager.class);
            manager.createNotificationChannel(channel);
        }
    }

    private Notification createNotification() {
        return new Notification.Builder(this, CHANNEL_ID)
            .setContentTitle("REKO Activo")
            .setContentText("Protegiendo tu enfoque...")
            .setSmallIcon(android.R.drawable.ic_dialog_info)
            .build();
    }

    /*private void startMonitoring() {
        new Thread(() -> {
            while (true) {
                try {
                    Thread.sleep(1000);

                    String currentApp = getCurrentAppPackage();
                    if (currentApp == null) continue;

                    String blockedApps = getSharedPreferences("REKO", MODE_PRIVATE)
                        .getString("RedesBloqueadas", "");

                    if (blockedApps.isEmpty()) continue;

                    String[] apps = blockedApps.split(",");
                    for (String pkg : apps) {
                        if (pkg.trim().equals(currentApp)) {
                            String appName = packageToAppName(currentApp);
                            //showIntervencion(appName);
                            break;
                        }
                    }
                } catch (Exception e) {
                    e.printStackTrace();
                }
            }
        }).start();
    }*/

    private String getCurrentAppPackage() {
        try {
            UsageStatsManager usm = (UsageStatsManager) getSystemService(Context.USAGE_STATS_SERVICE);
            long time = System.currentTimeMillis();
            List<UsageStats> appList = usm.queryUsageStats(UsageStatsManager.INTERVAL_DAILY, time - 1000*60, time);
            
            if (appList != null && !appList.isEmpty()) {
                SortedMap<Long, UsageStats> mySortedMap = new TreeMap<>();
                for (UsageStats usageStats : appList) {
                    mySortedMap.put(usageStats.getLastTimeUsed(), usageStats);
                }
                if (!mySortedMap.isEmpty()) {
                    return mySortedMap.get(mySortedMap.lastKey()).getPackageName();
                }
            }
        } catch (Exception e) {
            e.printStackTrace();
        }
        return null;
    }

    private String packageToAppName(String pkg) {
        switch (pkg) {
            case "com.instagram.android": return "Instagram";
            case "com.facebook.katana": return "Facebook";
            case "com.google.android.youtube": return "YouTube";
            case "com.whatsapp": return "WhatsApp";
            case "org.telegram.messenger": return "Telegram";
            case "com.twitter.android": return "Twitter";
            case "com.zhiliaoapp.musically": return "TikTok";
            default: return "esa app";
        }
    }

    /*private void showIntervencion(String appName) {
        try {
            Intent intent = new Intent(this, com.saes.reko.IntervencionOverlayActivity.class);
            intent.putExtra("blockedAppName", appName);
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK |
                            Intent.FLAG_ACTIVITY_CLEAR_TOP |
                            Intent.FLAG_ACTIVITY_SINGLE_TOP |
                            Intent.FLAG_ACTIVITY_EXCLUDE_FROM_RECENTS);
            
            getApplicationContext().startActivity(intent);

            Vibrator v = (Vibrator) getSystemService(Context.VIBRATOR_SERVICE);
            if (v != null && v.hasVibrator()) {
                v.vibrate(300);
            }
        } catch (Exception e) {
            e.printStackTrace();
        }
    }*/

    @Override
    public void onDestroy() {
        super.onDestroy();
        // Reiniciar si matan el servicio
        Intent restart = new Intent(this, FocusMonitorService.class);
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            startForegroundService(restart);
        } else {
            startService(restart);
        }
    }
}
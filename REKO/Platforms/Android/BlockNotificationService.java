package com.saes.reko;

import android.service.notification.NotificationListenerService;
import android.service.notification.StatusBarNotification;
import android.content.SharedPreferences;
import android.preference.PreferenceManager;
import android.app.Notification;
import android.content.Context;
import android.app.PendingIntent;
import android.app.NotificationManager;
import android.os.Build;
import android.app.NotificationChannel;

public class BlockNotificationService extends NotificationListenerService {

    @Override
    public void onNotificationPosted(StatusBarNotification sbn) {
        String packageName = sbn.getPackageName();

        SharedPreferences prefs = PreferenceManager.getDefaultSharedPreferences(getApplicationContext());
        String bloqueadas = prefs.getString("RedesBloqueadas", "");

        if (bloqueadas.contains("Facebook") && packageName.contains("facebook")) {
            cancelNotification(sbn.getKey());
            showBlockedAppNotification("Facebook");
        } else if (bloqueadas.contains("Instagram") && packageName.contains("instagram")) {
            cancelNotification(sbn.getKey());
            showBlockedAppNotification("Instagram");
        } else if (bloqueadas.contains("YouTube") && packageName.toLowerCase().contains("youtube")) {
            cancelNotification(sbn.getKey());
            showBlockedAppNotification("YouTube");
        }
    }

    private void showBlockedAppNotification(String appName) {
        Context context = getApplicationContext();
        NotificationManager manager = (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE);

        // Crear canal si es necesario
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            NotificationChannel channel = new NotificationChannel("REKO_BLOCKED", "REKO App Blocked", NotificationManager.IMPORTANCE_HIGH);
            channel.setDescription("Notificaciones de apps bloqueadas por REKO");
            manager.createNotificationChannel(channel);
        }

        Notification.Builder builder = Build.VERSION.SDK_INT >= Build.VERSION_CODES.O ?
            new Notification.Builder(context, "REKO_BLOCKED") :
            new Notification.Builder(context);

        builder.setContentTitle("REKO: App bloqueada")
               .setContentText(appName + " se ha bloqueado la app.")
               .setSmallIcon(android.R.drawable.ic_dialog_alert)
               .setAutoCancel(true);

        manager.notify(appName.hashCode(), builder.build());
    }
}

// Classes/FocusPermissions.cs
#if ANDROID
using Android.App;
using Android.Content;
using Android.Provider;
#endif

namespace REKO.Classes;

public static class FocusPermissions
{
    public static bool TieneUsageAccess()
    {
#if ANDROID
        try
        {
            var context = Android.App.Application.Context;
            var usm = (Android.App.Usage.UsageStatsManager)context.GetSystemService("usagestats");
            var now = Java.Lang.JavaSystem.CurrentTimeMillis();
            var stats = usm.QueryUsageStats(Android.App.Usage.UsageStatsInterval.Daily, now - 1000 * 60, now);
            return stats != null && stats.Count > 0;
        }
        catch
        {
            return false;
        }
#else
        return true;
#endif
    }

    public static bool TieneNotiListener()
    {
#if ANDROID
        try
        {
            var context = Android.App.Application.Context;
            var enabledListeners = Android.Provider.Settings.Secure.GetString(
                context.ContentResolver,
                "enabled_notification_listeners");

            return !string.IsNullOrEmpty(enabledListeners) &&
                   enabledListeners.Contains(context.PackageName);
        }
        catch
        {
            return false;
        }
#else
        return true;
#endif
    }

    public static bool TieneOverlayPermission()
    {
#if ANDROID
    try
    {
        var context = Android.App.Application.Context;
        return Android.Provider.Settings.CanDrawOverlays(context);
    }
    catch
    {
        return false;
    }
#else
        return true;
#endif
    }
}
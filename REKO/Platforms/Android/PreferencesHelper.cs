#if ANDROID
using Android.Preferences; // OK para SharedPreferences
#endif

namespace REKO;

public static class PreferencesHelper
{
#if ANDROID
    public static void SetRedesBloqueadas(string csv)
    {
        // Evita cualquier alias con el calificador global::
        var ctx = global::Android.App.Application.Context;
        var prefs = global::Android.Preferences.PreferenceManager.GetDefaultSharedPreferences(ctx);
        using var edit = prefs.Edit();
        edit.PutString("RedesBloqueadas", csv ?? string.Empty);
        edit.Apply();
    }
#else
    public static void SetRedesBloqueadas(string csv)
    {
        // no-op en otras plataformas
    }
#endif
}

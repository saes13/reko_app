using Firebase.Database;
using Firebase.Database.Query;
using REKO.Services;
using System.Collections.Generic;
using System.Linq;
#if ANDROID
using Android.Content;
using Android.App;
using Android.OS;
#endif

namespace REKO.Classes;

public static class FocusAutoScheduler
{
    private static bool _running;
    private static bool _serviceOn;
    private const string FocusServiceRunningKey = "FocusServiceRunning";
    private const string FocusSessionStartedDate = "FocusSessionStartedDate";

    private static bool _hbRunning;
    private static DateTime _lastBeat = DateTime.MinValue;
    private const int HeartbeatMinutes = 5;

    public static void Start() => _ = StartAsync();

    public static async Task StartAsync()
    {
        if (_running) return;
        _running = true;
        await EvaluateNowAsync();

        while (_running)
        {
            await Task.Delay(TimeSpan.FromMinutes(1));
            if (_running) await EvaluateNowAsync();
        }
    }

    public static void Stop()
    {
        _running = false;
        StopHeartbeat();
    }

    public static async Task EvaluateNowAsync()
    {
        try
        {
            string userId = Preferences.Get("user_id", "");
            if (string.IsNullOrEmpty(userId))
            {
                await EnsureStoppedAsync();
                return;
            }

            var firebase = new FirebaseDatabaseService();
            var bloques = await firebase.ObtenerBloquesEnfoque(userId);

            BloqueEnfoque bloqueActivo = null;
            List<string> appsBloqueadas = new();

            if (bloques != null)
            {
                foreach (var bloque in bloques)
                {
                    if (EsBloqueActivo(bloque))
                    {
                        bloqueActivo = bloque;
                        appsBloqueadas = bloque.ObtenerAppsBloqueadas();
                        break;
                    }
                }
            }

            if (bloqueActivo != null && appsBloqueadas.Any())
            {
                Console.WriteLine($"BLOQUE ACTIVO: {bloqueActivo.Nombre} | Apps: {string.Join(", ", appsBloqueadas)}");

                string paquetes = string.Join(",", appsBloqueadas.Select(AppToPackage));
                Preferences.Set("RedesBloqueadas", paquetes);
                Preferences.Set("BloqueoActivo", true);
                Preferences.Set("BloqueActivo_Nombre", bloqueActivo.Nombre);

                await EnsureStartedAsync();
                await RegistrarSesionSiEsNuevoDia(userId);
                StartHeartbeat(userId);
            }
            else
            {
                Console.WriteLine("SIN BLOQUEO ACTIVO");
                Preferences.Set("BloqueoActivo", false);
                StopHeartbeat();
                await EnsureStoppedAsync();
            }
        }
        catch (System.Exception ex) // ← System.Exception
        {
            Console.WriteLine($"Error FocusAutoScheduler: {ex.Message}");
        }
    }

    private static bool EsBloqueActivo(BloqueEnfoque bloque)
    {
        var ahora = DateTime.Now;
        var diaActual = ahora.DayOfWeek;
        var horaActual = ahora.Hour;

        var diasMap = new Dictionary<DayOfWeek, string>
        {
            { DayOfWeek.Monday, "Lun" }, { DayOfWeek.Tuesday, "Mar" }, { DayOfWeek.Wednesday, "Mié" },
            { DayOfWeek.Thursday, "Jue" }, { DayOfWeek.Friday, "Vie" }, { DayOfWeek.Saturday, "Sáb" },
            { DayOfWeek.Sunday, "Dom" }
        };

        return bloque.Dias.Contains(diasMap[diaActual]) &&
               horaActual >= bloque.HoraInicio && horaActual < bloque.HoraFin;
    }

    private static string AppToPackage(string app) => app switch
    {
        "Instagram" => "com.instagram.android",
        "Facebook" => "com.facebook.katana",
        "YouTube" => "com.google.android.youtube",
        "WhatsApp" => "com.whatsapp",
        "Telegram" => "org.telegram.messenger",
        "Twitter" => "com.twitter.android",
        "TikTok" => "com.zhiliaoapp.musically",
        _ => ""
    };

    private static void StartHeartbeat(string userId)
    {
        if (_hbRunning) return;
        _hbRunning = true;
        _lastBeat = DateTime.UtcNow;

        Device.StartTimer(TimeSpan.FromMinutes(HeartbeatMinutes), () =>
        {
            if (!_hbRunning || !Preferences.Get("BloqueoActivo", false))
            {
                StopHeartbeat();
                return false;
            }
            _ = OnHeartbeatTickAsync(userId);
            return true;
        });
    }

    private static void StopHeartbeat() => _hbRunning = false;

    private static async Task OnHeartbeatTickAsync(string userId)
    {
        var now = DateTime.UtcNow;
        var delta = (int)System.Math.Floor((now - _lastBeat).TotalMinutes); // ← System.Math
        _lastBeat = now;
        if (delta <= 0) return;

        await FirebaseDatabaseService.IncrementarMinutosEnfoque(userId, delta);
        Console.WriteLine($"HEARTBEAT: +{delta} min");
    }

    private static async Task RegistrarSesionSiEsNuevoDia(string userId)
    {
        string hoy = DateTime.Today.ToString("yyyy-MM-dd");
        if (Preferences.Get(FocusSessionStartedDate, "") != hoy)
        {
            await FirebaseDatabaseService.RegistrarInicioSesion(userId);
            Preferences.Set(FocusSessionStartedDate, hoy);
        }
    }

    private static Task EnsureStartedAsync()
    {
        if (_serviceOn) return Task.CompletedTask;

#if ANDROID
    try
    {
        string paquetes = Preferences.Get("RedesBloqueadas", "");
        if (string.IsNullOrEmpty(paquetes)) return Task.CompletedTask;

        var ctx = Android.App.Application.Context;
        var intent = new Intent();
        intent.SetClassName(ctx.PackageName, ctx.PackageName + ".FocusMonitorService");
        intent.PutExtra("apps", paquetes);
        
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            ctx.StartForegroundService(intent);
        else
            ctx.StartService(intent);

        Console.WriteLine($"SERVICIO INICIADO: {paquetes}");
    }
    catch (System.Exception ex)
    {
        Console.WriteLine($"Error servicio: {ex.Message}");
    }
#endif

        _serviceOn = true;
        Preferences.Set(FocusServiceRunningKey, true);
        return Task.CompletedTask;
    }

    private static Task EnsureStoppedAsync()
    {
        if (!_serviceOn) return Task.CompletedTask;

#if ANDROID
        try
        {
            var ctx = Android.App.Application.Context;
            var intent = new Intent();
            intent.SetClassName(ctx.PackageName, ctx.PackageName + ".FocusMonitorService");
            ctx.StopService(intent);
            Console.WriteLine("SERVICIO DETENIDO");
        }
        catch (System.Exception ex) // ← System.Exception
        {
            Console.WriteLine($"Error deteniendo servicio: {ex.Message}");
        }
#endif

        _serviceOn = false;
        Preferences.Set(FocusServiceRunningKey, false);
        return Task.CompletedTask;
    }

    // === ESTADÍSTICAS EXTRA: DESCANSOS, MINIJUEGOS, DESBLOQUEOS ===
    public static async Task AddBreakAsync(int delta = 1)
    {
        string userId = Preferences.Get("user_id", "");
        if (string.IsNullOrEmpty(userId)) return;

        try
        {
            string hoy = DateTime.Today.ToString("yyyy-MM-dd");
            var firebase = new FirebaseClient("https://reko-584c4-default-rtdb.firebaseio.com/");
            var path = $"estadisticas_enfoque/{userId}/{hoy}";

            var snapshot = await firebase.Child(path).OnceSingleAsync<Dictionary<string, object>>() ?? new();

            int current = 0;
            if (snapshot.TryGetValue("descansos", out var val) && val is long l) current = (int)l;
            else if (snapshot.TryGetValue("descansos", out val) && val is int i) current = i;

            snapshot["descansos"] = current + delta;
            snapshot["ultima_actualizacion"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await firebase.Child(path).PutAsync(snapshot);
            Console.WriteLine($"DESCANSO +{delta} → Firebase");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error AddBreakAsync: {ex.Message}");
        }
    }

    public static async Task AddMiniGameAsync(int delta = 1)
    {
        string userId = Preferences.Get("user_id", "");
        if (string.IsNullOrEmpty(userId)) return;

        try
        {
            string hoy = DateTime.Today.ToString("yyyy-MM-dd");
            var firebase = new FirebaseClient("https://reko-584c4-default-rtdb.firebaseio.com/");
            var path = $"estadisticas_enfoque/{userId}/{hoy}";

            var snapshot = await firebase.Child(path).OnceSingleAsync<Dictionary<string, object>>() ?? new();

            int current = 0;
            if (snapshot.TryGetValue("minijuegos", out var val) && val is long l) current = (int)l;
            else if (snapshot.TryGetValue("minijuegos", out val) && val is int i) current = i;

            snapshot["minijuegos"] = current + delta;
            snapshot["ultima_actualizacion"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await firebase.Child(path).PutAsync(snapshot);
            Console.WriteLine($"MINIJUEGO +{delta} → Firebase");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error AddMiniGameAsync: {ex.Message}");
        }
    }

    public static async Task ReportScreenUnlockAsync(int delta = 1)
    {
        string userId = Preferences.Get("user_id", "");
        if (string.IsNullOrEmpty(userId)) return;

        try
        {
            string hoy = DateTime.Today.ToString("yyyy-MM-dd");
            var firebase = new FirebaseClient("https://reko-584c4-default-rtdb.firebaseio.com/");
            var path = $"estadisticas_enfoque/{userId}/{hoy}";

            var snapshot = await firebase.Child(path).OnceSingleAsync<Dictionary<string, object>>() ?? new();

            int current = 0;
            if (snapshot.TryGetValue("desbloqueos", out var val) && val is long l) current = (int)l;
            else if (snapshot.TryGetValue("desbloqueos", out val) && val is int i) current = i;

            snapshot["desbloqueos"] = current + delta;
            snapshot["ultima_actualizacion"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await firebase.Child(path).PutAsync(snapshot);

            // También guardamos intento fallido
            //await FirebaseDatabaseService.GuardarIntentoApp(userId, new IntentoApp
            //{
            //    AppNombre = "Pantalla desbloqueada",
            //    Fecha = DateTime.Today.ToString("yyyy-MM-dd"),
            //    DiaSemana = DateTime.Now.DayOfWeek.ToString(),
            //    Hora = DateTime.Now.Hour
            //});

            Console.WriteLine($"DESBLOQUEO +{delta} → Firebase");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error ReportScreenUnlockAsync: {ex.Message}");
        }
    }
}
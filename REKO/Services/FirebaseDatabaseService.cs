using Firebase.Database;
using Firebase.Database.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace REKO.Services
{
    public class FirebaseDatabaseService
    {
        private readonly FirebaseClient _firebase;

        private const string FirebaseDatabaseUrl = "https://reko-584c4-default-rtdb.firebaseio.com/";

        public FirebaseDatabaseService()
        {
            _firebase = new FirebaseClient(FirebaseDatabaseUrl);
            MessagingCenter.Subscribe<HomePage, List<string>>(this, "BloqueoActivado", OnBloqueoActivado);
            MessagingCenter.Subscribe<HomePage>(this, "BloqueoDesactivado", OnBloqueoDesactivado);
        }

        private void OnBloqueoActivado(HomePage sender, List<string> appsBloqueadas)
        {
            Console.WriteLine($"🔒 FirebaseService: Bloqueo activado para {appsBloqueadas.Count} apps");
            // Aquí puedes hacer algo cuando se active el bloqueo
        }

        private void OnBloqueoDesactivado(HomePage sender)
        {
            Console.WriteLine("🔓 FirebaseService: Bloqueo desactivado");
            // Aquí puedes hacer algo cuando se desactive el bloqueo
        }

        public async Task<bool> GuardarInicioMinijuego(string userId, string minijuegoId, string minijuegoNombre)
        {
            try
            {
                var registro = new
                {
                    UsuarioId = userId,
                    MinijuegoId = minijuegoId,
                    MinijuegoNombre = minijuegoNombre,
                    FechaInicio = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    Tipo = "inicio"
                };

                await _firebase
                    .Child("minijuegos")
                    .Child(userId)
                    .Child(DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
                    .PutAsync(registro);

                Console.WriteLine($"✅ Minijuego guardado: {minijuegoNombre} para usuario {userId}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando minijuego: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> GuardarResultadoMinijuego(string userId, object resultados)
        {
            try
            {
                await _firebase
                    .Child("resultados_minijuegos")
                    .Child(userId)
                    .Child(DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
                    .PutAsync(resultados);

                Console.WriteLine($"✅ Resultados guardados para usuario {userId}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando resultados: {ex.Message}");
                return false;
            }
        }

        public class AppBlockingService
        {
            public bool ShouldBlockApp(string appPackageName)
            {
                try
                {
                    bool bloqueoActivo = Preferences.Default.Get("BloqueoActivo", false);

                    if (!bloqueoActivo)
                        return false;

                    var appsBloqueadasCsv = Preferences.Default.Get("AppsBloqueadasActivas", "");
                    var appsBloqueadas = appsBloqueadasCsv.Split(',', StringSplitOptions.RemoveEmptyEntries);

                    var appName = MapPackageToAppName(appPackageName);

                    return appsBloqueadas.Contains(appName);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Error verificando bloqueo: {ex.Message}");
                    return false;
                }
            }

            private string MapPackageToAppName(string packageName)
            {
                var mapping = new Dictionary<string, string>
                {
                    {"com.facebook.katana", "Facebook"},
                    {"com.instagram.android", "Instagram"},
                    {"com.google.android.youtube", "YouTube"},
                    {"com.twitter.android", "Twitter"},
                    {"com.whatsapp", "WhatsApp"},
                    {"org.telegram.messenger", "Telegram"}
                };

                return mapping.ContainsKey(packageName) ? mapping[packageName] : packageName;
            }
        }

        public async Task<List<RegistroMinijuego>> ObtenerMinijuegosUsuario(string userId)
        {
            try
            {
                var registros = await _firebase
                    .Child("minijuegos")
                    .Child(userId)
                    .OnceAsync<RegistroMinijuego>();

                return registros
                    .Select(x => x.Object)
                    .OrderByDescending(x => x.Timestamp)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo minijuegos: {ex.Message}");
                return new List<RegistroMinijuego>();
            }
        }

        public async Task<List<ResultadoMinijuego>> ObtenerResultadosUsuario(string userId)
        {
            try
            {
                var resultados = await _firebase
                    .Child("resultados_minijuegos")
                    .Child(userId)
                    .OnceAsync<ResultadoMinijuego>();

                return resultados
                    .Select(x => x.Object)
                    .OrderByDescending(x => x.Timestamp)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo resultados: {ex.Message}");
                return new List<ResultadoMinijuego>();
            }
        }

        public async Task<EstadisticasUsuario> ObtenerEstadisticasUsuario(string userId)
        {
            try
            {
                var minijuegos = await ObtenerMinijuegosUsuario(userId);
                var resultados = await ObtenerResultadosUsuario(userId);

                return new EstadisticasUsuario
                {
                    TotalMinijuegos = minijuegos.Count,
                    MinijuegosUnicos = minijuegos.Select(m => m.MinijuegoId).Distinct().Count(),
                    TotalCompletados = resultados.Count(r => r.Completado),
                    PrimerJuego = minijuegos.LastOrDefault()?.FechaInicio,
                    UltimoJuego = minijuegos.FirstOrDefault()?.FechaInicio
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo estadísticas: {ex.Message}");
                return new EstadisticasUsuario();
            }
        }

        //public async Task<bool> GuardarConfiguracionEnfoque(string userId, ConfiguracionEnfoque configuracion)
        //{
        //    try
        //    {
        //        await _firebase
        //            .Child("configuracion_enfoque")
        //            .Child(userId)
        //            .PutAsync(configuracion);

        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ Error guardando configuración de enfoque: {ex.Message}");
        //        return false;
        //    }
        //}

        //public async Task<ConfiguracionEnfoque> ObtenerConfiguracionEnfoque(string userId)
        //{
        //    try
        //    {
        //        var configuracion = await _firebase
        //            .Child("configuracion_enfoque")
        //            .Child(userId)
        //            .OnceSingleAsync<ConfiguracionEnfoque>();

        //        return configuracion;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ Error obteniendo configuración de enfoque: {ex.Message}");
        //        return null;
        //    }
        //}

        public async Task<EstadisticasEnfoque> ObtenerEstadisticasEnfoque(string userId)
        {
            try
            {
                var estadisticas = await _firebase
                    .Child("estadisticas_enfoque")
                    .Child(userId)
                    .OnceSingleAsync<EstadisticasEnfoque>();

                return estadisticas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo estadísticas de enfoque: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> GuardarEstadisticasEnfoque(string userId, EstadisticasEnfoque estadisticas)
        {
            try
            {
                await _firebase
                    .Child("estadisticas_enfoque")
                    .Child(userId)
                    .PutAsync(estadisticas);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando estadísticas de enfoque: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> EliminarBloqueEnfoque(string userId, string bloqueId)
        {
            try
            {
                var bloques = await ObtenerBloquesEnfoque(userId);

                if (bloques == null || !bloques.Any())
                    return false;

                var bloqueAEliminar = bloques.FirstOrDefault(b => b.Id == bloqueId);
                if (bloqueAEliminar == null)
                    return false;

                await _firebase
                    .Child("bloques_enfoque")
                    .Child(userId)
                    .Child(bloqueId)
                    .DeleteAsync();

                Console.WriteLine($"✅ Bloque eliminado: {bloqueAEliminar.Nombre} para usuario {userId}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error eliminando bloque: {ex.Message}");
                return false;
            }
        }

        public async Task<List<EstadisticaSemanalEnfoque>> ObtenerEstadisticasSemanalesEnfoque(string userId)
        {
            try
            {
                var estadisticas = await _firebase
                    .Child("estadisticas_semanales_enfoque")
                    .Child(userId)
                    .OnceAsync<EstadisticaSemanalEnfoque>();

                return estadisticas
                    .Select(x => x.Object)
                    .Where(x => EsDeEstaSemana(x.Fecha))
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo estadísticas semanales: {ex.Message}");
                return new List<EstadisticaSemanalEnfoque>();
            }
        }

        private bool EsDeEstaSemana(string fechaStr)
        {
            if (DateTime.TryParse(fechaStr, out DateTime fecha))
            {
                var hoy = DateTime.Today;
                var inicioSemana = hoy.AddDays(-(int)hoy.DayOfWeek + 1); // Lunes
                var finSemana = inicioSemana.AddDays(6); // Domingo

                return fecha >= inicioSemana && fecha <= finSemana;
            }
            return false;
        }

        public async Task<List<BloqueEnfoque>> ObtenerBloquesEnfoque(string userId)
        {
            try
            {
                var bloques = await _firebase
                    .Child("bloques_enfoque")
                    .Child(userId)
                    .OnceAsync<BloqueEnfoque>();

                return bloques.Select(x => x.Object).ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo bloques de enfoque: {ex.Message}");
                return new List<BloqueEnfoque>();
            }
        }
        public async Task<bool> GuardarBloqueEnfoque(string userId, BloqueEnfoque bloque)
        {
            try
            {
                await _firebase
                    .Child("bloques_enfoque")
                    .Child(userId)
                    .Child(bloque.Id)
                    .PutAsync(bloque);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando bloque de enfoque: {ex.Message}");
                return false;
            }
        }
        public async Task<EstadisticasCumplimiento> ObtenerEstadisticasCumplimiento(string userId, string tipoVista = "semanal")
        {
            try
            {
                var bloques = await ObtenerBloquesEnfoque(userId);
                var intentos = await ObtenerIntentosApps(userId, tipoVista);

                var estadisticas = new EstadisticasCumplimiento
                {
                    PorcentajeGeneral = CalcularPorcentajeCumplimiento(bloques, intentos),
                    Bloques = new List<BloqueCumplimiento>()
                };

                foreach (var bloque in bloques)
                {
                    var intentosBloque = intentos
                        .Where(i => i.Hora >= bloque.HoraInicio && i.Hora <= bloque.HoraFin &&
                                   bloque.Dias.Contains(i.DiaSemana))
                        .ToList();

                    estadisticas.Bloques.Add(new BloqueCumplimiento
                    {
                        Bloque = bloque,
                        IntentosFallidos = intentosBloque.Count,
                        PorcentajeCumplimiento = CalcularCumplimientoBloque(intentosBloque.Count),
                        ColorProgreso = ObtenerColorProgreso(intentosBloque.Count)
                    });
                }

                return estadisticas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo estadísticas de cumplimiento: {ex.Message}");
                return new EstadisticasCumplimiento();
            }
        }
        public async Task<bool> GuardarIntentoApp(string userId, IntentoApp intento)
        {
            try
            {
                await _firebase
                    .Child("intentos_apps")
                    .Child(userId)
                    .Child(DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
                    .PutAsync(intento);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando intento de app: {ex.Message}");
                return false;
            }
        }

        public async Task<List<IntentoApp>> ObtenerIntentosApps(string userId, string periodo = "semanal")
        {
            try
            {
                var intentos = await _firebase
                    .Child("intentos_apps")
                    .Child(userId)
                    .OnceAsync<IntentoApp>();

                var listaIntentos = intentos.Select(x => x.Object).ToList();

                // Filtrar por período
                var fechaLimite = periodo == "diario"
                    ? DateTime.Today
                    : DateTime.Today.AddDays(-6);

                return listaIntentos
                    .Where(i => DateTime.Parse(i.Fecha) >= fechaLimite)
                    .OrderBy(i => DateTime.Parse(i.Fecha))
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo intentos de apps: {ex.Message}");
                return new List<IntentoApp>();
            }
        }
        public async Task<ResumenIntentos> ObtenerResumenIntentos(string userId)
        {
            try
            {
                var intentos = await ObtenerIntentosApps(userId, "semanal");
                var intentosPorDia = intentos
                    .GroupBy(i => DateTime.Parse(i.Fecha).DayOfWeek)
                    .ToDictionary(g => g.Key, g => g.Count());

                var totalSemanal = intentos.Count;
                var mensajeMotivador = GenerarMensajeMotivador(totalSemanal, intentosPorDia);

                return new ResumenIntentos
                {
                    TotalSemanal = totalSemanal,
                    IntentosPorDia = intentosPorDia,
                    MensajeMotivador = mensajeMotivador
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo resumen de intentos: {ex.Message}");
                return new ResumenIntentos();
            }
        }
        public async Task<bool> GuardarDescanso(string userId, Descanso descanso)
        {
            try
            {
                await _firebase
                    .Child("descansos")
                    .Child(userId)
                    .Child(DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
                    .PutAsync(descanso);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando descanso: {ex.Message}");
                return false;
            }
        }

        public async Task<DistribucionDescansos> ObtenerDistribucionDescansos(string userId)
        {
            try
            {
                var descansos = await _firebase
                    .Child("descansos")
                    .Child(userId)
                    .OnceAsync<Descanso>();

                var descansosEstaSemana = descansos
                    .Select(x => x.Object)
                    .Where(d => DateTime.Parse(d.Fecha) >= DateTime.Today.AddDays(-6))
                    .ToList();

                var frecuenciaPorHora = new Dictionary<int, int>();
                for (int hora = 8; hora <= 20; hora++)
                {
                    frecuenciaPorHora[hora] = descansosEstaSemana
                        .Count(d => d.HoraInicio == hora);
                }

                var horasConcentracion = frecuenciaPorHora
                    .Where(kvp => kvp.Value > 0)
                    .OrderByDescending(kvp => kvp.Value)
                    .Take(3)
                    .Select(kvp => kvp.Key)
                    .ToList();

                var consejo = GenerarConsejoDescansos(frecuenciaPorHora);

                return new DistribucionDescansos
                {
                    FrecuenciaPorHora = frecuenciaPorHora,
                    HorasConcentracion = horasConcentracion,
                    Consejo = consejo,
                    TotalDescansos = descansosEstaSemana.Count
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error obteniendo distribución de descansos: {ex.Message}");
                return new DistribucionDescansos();
            }
        }

        public static async Task IncrementarMinutosEnfoque(string userId, int minutos)
        {
            try
            {
                string hoy = DateTime.Today.ToString("yyyy-MM-dd");
                var firebase = new FirebaseClient("https://reko-584c4-default-rtdb.firebaseio.com/");

                var path = $"estadisticas_enfoque/{userId}/{hoy}";
                var snapshot = await firebase.Child(path).OnceSingleAsync<Dictionary<string, object>>() ?? new();

                long current = 0;
                if (snapshot.TryGetValue("minutos", out var val) && val is long l)
                    current = l;

                snapshot["minutos"] = current + minutos;
                snapshot["ultima_actualizacion"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                await firebase.Child(path).PutAsync(snapshot);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error incrementando minutos: {ex.Message}");
            }
        }

        public static async Task RegistrarInicioSesion(string userId)
        {
            try
            {
                string hoy = DateTime.Today.ToString("yyyy-MM-dd");
                var firebase = new FirebaseClient("https://reko-584c4-default-rtdb.firebaseio.com/");

                var path = $"estadisticas_enfoque/{userId}/{hoy}";
                var data = new Dictionary<string, object>
                {
                    ["inicio_sesion"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    ["minutos"] = 0
                };

                await firebase.Child(path).PutAsync(data);
            }
            catch { }
        }

        private double CalcularPorcentajeCumplimiento(List<BloqueEnfoque> bloques, List<IntentoApp> intentos)
        {
            if (!bloques.Any()) return 0;

            double totalCumplimiento = 0;
            foreach (var bloque in bloques)
            {
                var intentosBloque = intentos
                    .Where(i => i.Hora >= bloque.HoraInicio && i.Hora <= bloque.HoraFin &&
                               bloque.Dias.Contains(i.DiaSemana))
                    .Count();

                totalCumplimiento += CalcularCumplimientoBloque(intentosBloque);
            }

            return totalCumplimiento / bloques.Count;
        }

        private double CalcularCumplimientoBloque(int intentos)
        {
            // 0 intentos: 100%, 1 intento: 80%, 2 intentos: 60%, 3+ intentos: 40%
            return Math.Max(0.4, 1.0 - (intentos * 0.2));
        }

        private string ObtenerColorProgreso(int intentos)
        {
            return intentos switch
            {
                0 => "#10B981", // Verde
                1 => "#10B981", // Verde
                2 => "#F59E0B", // Naranja
                _ => "#EF4444"  // Rojo
            };
        }

        private string GenerarMensajeMotivador(int totalSemanal, Dictionary<DayOfWeek, int> intentosPorDia)
        {
            if (totalSemanal == 0) return "¡Perfecto! No tuviste distracciones esta semana.";

            var promedioDiario = totalSemanal / 7.0;
            var maximoDia = intentosPorDia.Values.Max();

            if (maximoDia <= 2)
                return "¡Excelente! Lograste reducir tus distracciones.";
            else if (maximoDia <= 5)
                return "Cada intento es una oportunidad de mejorar tu enfoque.";
            else
                return "Identificá los momentos de mayor distracción para trabajar en ellos.";
        }

        private string GenerarConsejoDescansos(Dictionary<int, int> frecuenciaPorHora)
        {
            var totalDescansos = frecuenciaPorHora.Values.Sum();
            var horasConDescansos = frecuenciaPorHora.Count(kvp => kvp.Value > 0);

            if (totalDescansos == 0)
                return "Probá incluir microdescansos por la mañana para mejorar tu productividad.";

            if (horasConDescansos <= 3)
                return "Mantené un equilibrio: distribuí mejor tus pausas durante el día.";

            if (frecuenciaPorHora.Values.Max() > 5)
                return "Menos pausas, más foco. Concentrá tus descansos en momentos específicos.";

            return "Buen equilibrio entre trabajo y descansos. ¡Seguí así!";
        }

        // Obtener información del usuario desde Firebase Authentication
        public async Task<UserInfo> ObtenerInformacionUsuario(string userId)
        {
            try
            {
                var userInfo = await _firebase
                    .Child("users")
                    .Child(userId)
                    .OnceSingleAsync<UserInfo>();

                return userInfo;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error obteniendo información del usuario: {ex.Message}");
                return null;
            }
        }
    }

    public class UserInfo
    {
        public string UserId { get; set; }
        public string DisplayName { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public string PhotoUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class RegistroMinijuego
    {
        public string UsuarioId { get; set; }
        public string MinijuegoId { get; set; }
        public string MinijuegoNombre { get; set; }
        public string FechaInicio { get; set; }
        public long Timestamp { get; set; }
        public string Tipo { get; set; }
    }

    public class ResultadoMinijuego
    {
        public string UsuarioId { get; set; }
        public string MinijuegoId { get; set; }
        public string MinijuegoNombre { get; set; }
        public string FechaInicio { get; set; }
        public string FechaFin { get; set; }
        public int TiempoTotalSegundos { get; set; }
        public int Intentos { get; set; }
        public int ParesEncontrados { get; set; }
        public int TotalPares { get; set; }
        public bool Completado { get; set; }
        public long Timestamp { get; set; }
    }

    public class EstadisticasUsuario
    {
        public int TotalMinijuegos { get; set; }
        public int MinijuegosUnicos { get; set; }
        public int TotalCompletados { get; set; }
        public string PrimerJuego { get; set; }
        public string UltimoJuego { get; set; }
    }

    public class EstadisticasEnfoque
    {
        public string UsuarioId { get; set; }
        public int MinutosHoy { get; set; }
        public int DescansosHoy { get; set; }
        public int RachaActual { get; set; }
        public int TotalMinutos { get; set; }
        public int TotalMinutosEstaSemana { get; set; }
        public int TotalSesiones { get; set; }
        public string FechaActualizacion { get; set; }
        public long Timestamp { get; set; }
    }
    
    public class EstadisticaSemanalEnfoque
    {
        public string UsuarioId { get; set; }
        public string DiaSemana { get; set; }
        public int Minutos { get; set; }
        public int Descansos { get; set; }
        public string Fecha { get; set; }
        public long Timestamp { get; set; }
    }

    public class BloqueEnfoque
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Nombre { get; set; }
        public string Color { get; set; } = "#7B61FF";
        public List<string> Dias { get; set; } = new();
        public int HoraInicio { get; set; }
        public int HoraFin { get; set; }
        public string HorarioDisplay => $"{HoraInicio:00}:00 - {HoraFin:00}:00";

        public List<string> AppsBloqueadas { get; set; } = new List<string>();
        public bool Facebook { get; set; }
        public bool Instagram { get; set; }
        public bool YouTube { get; set; }
        public bool Twitter { get; set; }
        public bool WhatsApp { get; set; }
        public bool Telegram { get; set; }

        public List<string> ObtenerAppsBloqueadas()
        {
            var apps = new List<string>();
            if (Facebook) apps.Add("Facebook");
            if (Instagram) apps.Add("Instagram");
            if (YouTube) apps.Add("YouTube");
            if (Twitter) apps.Add("Twitter");
            if (WhatsApp) apps.Add("WhatsApp");
            if (Telegram) apps.Add("Telegram");
            return apps;
        }
    }

    public class EstadisticasCumplimiento
    {
        public double PorcentajeGeneral { get; set; }
        public List<BloqueCumplimiento> Bloques { get; set; } = new();
    }

    public class BloqueCumplimiento
    {
        public BloqueEnfoque Bloque { get; set; }
        public int IntentosFallidos { get; set; }
        public double PorcentajeCumplimiento { get; set; }
        public string ColorProgreso { get; set; } = "#10B981";
    }

    public class IntentoApp
    {
        public string AppNombre { get; set; }
        public string Fecha { get; set; } = DateTime.Now.ToString("yyyy-MM-dd");
        public string DiaSemana { get; set; } = DateTime.Now.DayOfWeek.ToString();
        public int Hora { get; set; } = DateTime.Now.Hour;
        public bool Bloqueado { get; set; } = true;
    }

    public class ResumenIntentos
    {
        public int TotalSemanal { get; set; }
        public Dictionary<DayOfWeek, int> IntentosPorDia { get; set; } = new();
        public string MensajeMotivador { get; set; }
    }

    public class Descanso
    {
        public string Fecha { get; set; } = DateTime.Now.ToString("yyyy-MM-dd");
        public int HoraInicio { get; set; } = DateTime.Now.Hour;
        public int DuracionMinutos { get; set; } = 5;
        public string Tipo { get; set; } = "microdescanso";
    }

    public class DistribucionDescansos
    {
        public Dictionary<int, int> FrecuenciaPorHora { get; set; } = new();
        public List<int> HorasConcentracion { get; set; } = new();
        public string Consejo { get; set; }
        public int TotalDescansos { get; set; }
    }
}
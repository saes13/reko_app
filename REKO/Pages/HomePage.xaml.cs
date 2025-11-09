using REKO.Classes;
using REKO.Services;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Microsoft.Maui.Dispatching;

namespace REKO;

public partial class HomePage : ContentPage
{
    private readonly FirebaseDatabaseService _firebaseService;
    private string _userId;
    private const string WelcomeShownKey = "WelcomeShown_v1";
    private List<BloqueEnfoque> _bloquesActuales;

    private IDispatcherTimer _timer;

    public HomePage(FirebaseDatabaseService firebaseService)
    {
        InitializeComponent();

        _firebaseService = firebaseService;
        _userId = Preferences.Get("user_id", string.Empty);

        InicializarUI();

        MessagingCenter.Subscribe<EstablecerEnfoquePage, List<string>>(
            this, "ConfiguracionBloqueoActualizada", OnConfiguracionActualizada);
    }

    public HomePage() : this(new FirebaseDatabaseService())
    {
    }

    private void InicializarUI()
    {
        
    }

    private void OnConfiguracionActualizada(EstablecerEnfoquePage sender, List<string> redes)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            Console.WriteLine("Configuración actualizada recibida en HomePage");
            await CargarDatosUsuarioDesdeFirebase();
        });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CargarNombreUsuario();

        string photoUrl = Preferences.Get("photo_url", "");
        if (!string.IsNullOrEmpty(photoUrl))
        {
            ImgPerfil.Source = ImageSource.FromUri(new Uri(photoUrl));
        }

        //await FocusPermissions.EnsureAllOnFirstRunAsync(this);
        await CargarDatosUsuarioDesdeFirebase();
        IniciarVerificacionPeriodica();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        DetenerVerificacionPeriodica();
        MessagingCenter.Unsubscribe<EstablecerEnfoquePage, List<string>>(this, "ConfiguracionBloqueoActualizada");
    }

    private void IniciarVerificacionPeriodica()
    {
        _ = VerificarEstadoBloqueoPeriodico();

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(30);
        _timer.Tick += (s, e) => _ = VerificarEstadoBloqueoPeriodico();
        _timer.Start();

        Console.WriteLine("Timer de verificación periódica iniciado (cada 30 segundos)");
    }

    private void DetenerVerificacionPeriodica()
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Tick -= (s, e) => _ = VerificarEstadoBloqueoPeriodico();
            _timer = null;
            Console.WriteLine("Timer de verificación periódica detenido");
        }
    }

    private async Task VerificarEstadoBloqueoPeriodico()
    {
        try
        {
            if (_bloquesActuales != null && _bloquesActuales.Any())
            {
                Console.WriteLine("Verificación periódica del bloqueo...");
                await VerificarEstadoBloqueo(_bloquesActuales);
            }
            else
            {
                Console.WriteLine("No hay bloques actuales para verificar");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en verificación periódica: {ex.Message}");
        }
    }

    private async Task CargarDatosUsuarioDesdeFirebase()
    {
        try
        {
            await CargarNombreUsuario();

            if (string.IsNullOrEmpty(_userId))
            {
                MostrarValoresPorDefecto();
                return;
            }

            await CargarDatosFirebase();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error cargando desde Firebase: {ex.Message}");
            MostrarValoresPorDefecto();
        }
    }

    private async Task CargarNombreUsuario()
    {
        string nombre = Preferences.Get("user_name", "Usuario REKO");

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (LblNombreUsuario != null)
            {
                LblNombreUsuario.Text = $"¡Hola, {nombre}!";
                LblNombreUsuario.Opacity = 0;
                LblNombreUsuario.FadeTo(1, 800, Easing.CubicOut);
            }
        });
    }

    private async Task CargarDatosFirebase()
    {
        var bloquesTask = _firebaseService.ObtenerBloquesEnfoque(_userId);
        var estadisticasTask = _firebaseService.ObtenerEstadisticasEnfoque(_userId);

        await Task.WhenAll(bloquesTask, estadisticasTask);

        var bloques = bloquesTask.Result;
        var estadisticas = estadisticasTask.Result;

        _bloquesActuales = bloques ?? new List<BloqueEnfoque>();

        if (estadisticas != null && bloques != null && bloques.Any())
        {
            await ActualizarUI(bloques, estadisticas);
            await VerificarEstadoBloqueo(bloques);
        }
        else
        {
            MostrarValoresPorDefecto();
            Console.WriteLine("⚠️ No se encontraron bloques en Firebase");
        }
    }

    private async Task ActualizarUI(List<BloqueEnfoque> bloques, EstadisticasEnfoque estadisticas)
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            try
            {
                // 1. Actualizar tiempo de concentración con meta semanal
                var (tiempoTxt, metaTxt) = CalcularProgresoSemanal(bloques, estadisticas);
                //if (LblTiempoConcentracion != null)
                //    LblTiempoConcentracion.Text = $"{tiempoTxt} / {metaTxt}";

                // 2. Actualizar descansos del día
                //if (LblDescansos != null)
                //    LblDescansos.Text = estadisticas.DescansosHoy.ToString();

                // 3. Actualizar racha de días
                //if (LblRacha != null)
                //{
                //    LblRacha.Text = estadisticas.RachaActual > 0
                //        ? $"{estadisticas.RachaActual} días de racha"
                //        : "Sin racha";
                //}

                Console.WriteLine("✅ UI actualizada correctamente");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error actualizando UI: {ex.Message}");
                MostrarValoresPorDefecto();
            }
        });
    }

    private (string tiempoTxt, string metaTxt) CalcularProgresoSemanal(List<BloqueEnfoque> bloques, EstadisticasEnfoque estadisticas)
    {
        var metaSemanal = CalcularMetaSemanalTotal(bloques);
        var minutosEstaSemana = estadisticas.TotalMinutosEstaSemana;

        var tiempoTxt = FormatearMinutos(minutosEstaSemana);
        var metaTxt = metaSemanal <= 0 ? "sin meta semanal" : FormatearHoras(metaSemanal) + " meta semanal";

        if (metaSemanal > 0)
        {
            var porcentaje = (minutosEstaSemana / (metaSemanal * 60.0)) * 100;
            Console.WriteLine($"Progreso semanal: {porcentaje:0}% ({minutosEstaSemana}m / {metaSemanal}h)");
        }

        return (tiempoTxt, metaTxt);
    }

    private async Task VerificarEstadoBloqueo(List<BloqueEnfoque> bloques)
    {
        try
        {
            Console.WriteLine($"🔍 Verificando estado de bloqueo con {bloques?.Count} bloques");

            var appsBloqueadas = ObtenerAppsBloqueadasDeBloques(bloques);
            Console.WriteLine($"📱 Apps a bloquear encontradas: {appsBloqueadas.Count}");

            if (!appsBloqueadas.Any())
            {
                Console.WriteLine("ℹ️ No hay apps configuradas para bloquear");
                await ActualizarEstadoBloqueoUI(false, 0);
                await AplicarBloqueoEnSistema(false, appsBloqueadas);
                return;
            }

            // Verificar si estamos en un bloque activo
            var bloqueActivo = EncontrarBloqueActivo(bloques);

            if (bloqueActivo == null)
            {
                Console.WriteLine("ℹ️ No hay bloque activo en este momento");
                await ActualizarEstadoBloqueoUI(false, appsBloqueadas.Count);
                await AplicarBloqueoEnSistema(false, appsBloqueadas);
                return;
            }

            Console.WriteLine($"🎯 Bloqueo ACTIVO - {appsBloqueadas.Count} apps bloqueadas");
            Console.WriteLine($"⏰ Bloque: {bloqueActivo.Nombre} ({bloqueActivo.HoraInicio}:00-{bloqueActivo.HoraFin}:00)");

            await ActualizarEstadoBloqueoUI(true, appsBloqueadas.Count);
            await AplicarBloqueoEnSistema(true, appsBloqueadas);

        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error verificando estado de bloqueo: {ex.Message}");
            await ActualizarEstadoBloqueoUI(false, 0);
            await AplicarBloqueoEnSistema(false, null);
        }
    }

    private List<string> ObtenerAppsBloqueadasDeBloques(List<BloqueEnfoque> bloques)
    {
        var todasLasApps = new List<string>();

        foreach (var bloque in bloques)
        {
            if (bloque.AppsBloqueadas != null)
            {
                todasLasApps.AddRange(bloque.AppsBloqueadas);
            }
        }

        return todasLasApps.Distinct().ToList();
    }

    // ✅ NUEVO: Encontrar bloque activo
    private BloqueEnfoque EncontrarBloqueActivo(List<BloqueEnfoque> bloques)
    {
        var ahora = DateTime.Now;
        var diaActual = ahora.DayOfWeek;

        // Convertir día actual a formato corto español
        var diasCortos = new Dictionary<DayOfWeek, string>
        {
            {DayOfWeek.Monday, "Lun"},
            {DayOfWeek.Tuesday, "Mar"},
            {DayOfWeek.Wednesday, "Mié"},
            {DayOfWeek.Thursday, "Jue"},
            {DayOfWeek.Friday, "Vie"},
            {DayOfWeek.Saturday, "Sáb"},
            {DayOfWeek.Sunday, "Dom"}
        };

        var diaActualCorto = diasCortos[diaActual];
        var horaActual = ahora.Hour;

        foreach (var bloque in bloques)
        {
            // Verificar si hoy es uno de los días del bloque
            if (bloque.Dias.Contains(diaActualCorto))
            {
                // Verificar si estamos en el horario del bloque
                if (horaActual >= bloque.HoraInicio && horaActual < bloque.HoraFin)
                {
                    return bloque;
                }
            }
        }

        return null;
    }

    // ✅ MÉTODO MANTENIDO: Aplicar bloqueo en sistema
    private async Task AplicarBloqueoEnSistema(bool bloquear, List<string> appsABloquear)
    {
        try
        {
            if (bloquear && appsABloquear != null && appsABloquear.Any())
            {
                Console.WriteLine($"🔒 Aplicando bloqueo a {appsABloquear.Count} apps");

                // Guardar en preferencias para que otros servicios lo lean
                var csv = string.Join(",", appsABloquear);
                Preferences.Default.Set("AppsBloqueadasActivas", csv);
                Preferences.Default.Set("BloqueoActivo", true);

                // Notificar a otros componentes
                MessagingCenter.Send(this, "BloqueoActivado", appsABloquear);
            }
            else
            {
                Console.WriteLine("🔓 Desactivando bloqueo");

                // Limpiar preferencias
                Preferences.Default.Remove("AppsBloqueadasActivas");
                Preferences.Default.Set("BloqueoActivo", false);

                // Notificar a otros componentes
                MessagingCenter.Send(this, "BloqueoDesactivado");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error aplicando bloqueo en sistema: {ex.Message}");
        }
    }

    private async Task ActualizarEstadoBloqueoUI(bool bloqueoActivo, int cantidadApps)
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            try
            {
                // Tu código existente de UI aquí
                Console.WriteLine($"🎯 UI: Bloqueo {(bloqueoActivo ? "ACTIVO" : "INACTIVO")} ({cantidadApps} apps)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error actualizando UI de bloqueo: {ex.Message}");
            }
        });
    }

    // ✅ CAMBIO: Calcular meta semanal usando bloques
    private static double CalcularMetaSemanalTotal(List<BloqueEnfoque> bloques)
    {
        if (bloques == null || !bloques.Any())
            return 0;

        double totalHorasSemana = 0;

        foreach (var bloque in bloques)
        {
            // Calcular duración del bloque en horas
            var duracionBloque = bloque.HoraFin - bloque.HoraInicio;
            var horasPorDia = Math.Max(0, duracionBloque);

            // Multiplicar por cantidad de días
            totalHorasSemana += horasPorDia * bloque.Dias.Count;
        }

        return Math.Round(totalHorasSemana, 1);
    }

    private static string FormatearMinutos(int minutos)
    {
        if (minutos <= 0) return "0m";
        var h = minutos / 60;
        var m = minutos % 60;
        return h > 0 ? $"{h}h {m}m" : $"{m}m";
    }

    private static string FormatearHoras(double horas)
    {
        if (horas <= 0) return "0h";

        var horasEnteras = (int)Math.Floor(horas);
        var minutos = (int)((horas - horasEnteras) * 60);

        return minutos > 0 ? $"{horasEnteras}h {minutos}m" : $"{horasEnteras}h";
    }

    private void MostrarValoresPorDefecto()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            //if (LblTiempoConcentracion != null) LblTiempoConcentracion.Text = "0m / sin meta semanal";
            //if (LblDescansos != null) LblDescansos.Text = "0";
            //if (LblRacha != null) LblRacha.Text = "Sin racha";
        });
    }

    // ... el resto de tus métodos de navegación se mantienen igual ...

    private async void OnFabPlusTapped(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new NavigationPage(new SuperFocusPage()));
    }

    private async void IrAEstablecerEnfoque(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EstablecerEnfoquePage());
    }

    private async void IrAMinijuegos(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new MinijuegosPage());
    }

    private async void IrAAprender(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AprenderPage());
    }

    private async void IrAMisEstadisticas(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EstadisticasPage());
    }

    private async void IrAEstadisticasDeJuegos(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EstadisticasMemoriaPage());
    }

    private async void OnHomeIconTapped(object sender, EventArgs e)
    {
        await Navigation.PopToRootAsync();
    }

    private async void IrAMiPerfil(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new PerfilPage());
    }

    private async void IrARekoPlus(object sender, TappedEventArgs e)
    {
        Console.WriteLine("IrARekoPlus");
    }

    private async void AbrirPageIntervencion(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new FinalQuizPage());
    }
}
using Microcharts;
using SkiaSharp;
using System.Net.Http;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;
using REKO.Services;

namespace REKO
{
    public partial class EstadisticasPage : ContentPage
    {
        private readonly HttpClient _httpClient;
        private readonly FirebaseDatabaseService _firebaseService;
        private string _userId;

        public EstadisticasPage()
        {
            InitializeComponent();
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("https://rekoapi.pacientix.com/api/")
            };

            _firebaseService = new FirebaseDatabaseService();
            _userId = Preferences.Get("user_id", string.Empty);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarDatosFirebase();
        }

        private async Task CargarDatosFirebase()
        {
            try
            {
                var bloquesEnfoque = await _firebaseService.ObtenerBloquesEnfoque(_userId);
                var estadisticasCumplimiento = await ObtenerEstadisticasCumplimientoDesdeBloques(bloquesEnfoque);
                var resumenIntentos = await _firebaseService.ObtenerResumenIntentos(_userId);
                var distribucionDescansos = await _firebaseService.ObtenerDistribucionDescansos(_userId);

                ActualizarUIEstadisticas(estadisticasCumplimiento, resumenIntentos, distribucionDescansos);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando datos Firebase: {ex.Message}");
                //await DisplayAlert("Error", "No se pudieron cargar las estadísticas", "OK");

                CargarDatosEjemplo();
            }
        }

        private async Task<EstadisticasCumplimientoUI> ObtenerEstadisticasCumplimientoDesdeBloques(List<BloqueEnfoque> bloques)
        {
            if (bloques == null || !bloques.Any())
            {
                return new EstadisticasCumplimientoUI
                {
                    HorarioTrabajo = "Establece tu horario de trabajo",
                    HorarioEstudio = "Establece tu horario de estudio",
                    IntentosTrabajo = 0,
                    IntentosEstudio = 0,
                    PorcentajeCumplimiento = 0
                };
            }

            var intentos = await _firebaseService.ObtenerIntentosApps(_userId, "semanal");

            var trabajo = bloques.FirstOrDefault(b => b.Nombre.Contains("Trabajo") || b.Nombre.Contains("trabajo"));
            var estudio = bloques.FirstOrDefault(b => b.Nombre.Contains("Estudio") || b.Nombre.Contains("estudio"));

            int intentosTrabajo = trabajo != null ?
                CalcularIntentosParaBloque(trabajo, intentos) : 0;

            int intentosEstudio = estudio != null ?
                CalcularIntentosParaBloque(estudio, intentos) : 0;

            double porcentaje = CalcularPorcentajeCumplimientoGeneral(bloques, intentos);

            return new EstadisticasCumplimientoUI
            {
                HorarioTrabajo = trabajo != null ?
                    $"{ObtenerDiasDisplay(trabajo.Dias)} • {trabajo.HoraInicio}AM - {trabajo.HoraFin}PM" :
                    "Lunes a Viernes • 9AM - 5PM",
                HorarioEstudio = estudio != null ?
                    $"{ObtenerDiasDisplay(estudio.Dias)} • {estudio.HoraInicio}PM - {estudio.HoraFin}PM" :
                    "Lunes a Viernes • 6PM - 7PM",
                IntentosTrabajo = intentosTrabajo,
                IntentosEstudio = intentosEstudio,
                PorcentajeCumplimiento = (int)Math.Round(porcentaje * 100)
            };
        }

        private int CalcularIntentosParaBloque(BloqueEnfoque bloque, List<IntentoApp> intentos)
        {
            if (intentos == null || !intentos.Any()) return 1;

            return intentos.Count(i =>
                i.Hora >= bloque.HoraInicio &&
                i.Hora <= bloque.HoraFin &&
                bloque.Dias.Contains(i.DiaSemana)
            );
        }

        private double CalcularPorcentajeCumplimientoGeneral(List<BloqueEnfoque> bloques, List<IntentoApp> intentos)
        {
            if (!bloques.Any()) return 0.82;

            double totalCumplimiento = 0;
            foreach (var bloque in bloques)
            {
                var intentosBloque = CalcularIntentosParaBloque(bloque, intentos);
                var cumplimientoBloque = Math.Max(0.4, 1.0 - (intentosBloque * 0.2));
                totalCumplimiento += cumplimientoBloque;
            }

            return totalCumplimiento / bloques.Count;
        }

        private string ObtenerDiasDisplay(List<string> dias)
        {
            if (dias == null || !dias.Any()) return "Lunes a Viernes";

            var diasEspanol = new Dictionary<string, string>
            {
                {"Monday", "Lunes"}, {"Tuesday", "Martes"}, {"Wednesday", "Miércoles"},
                {"Thursday", "Jueves"}, {"Friday", "Viernes"}, {"Saturday", "Sábado"}, {"Sunday", "Domingo"}
            };

            var diasTraducidos = dias.Select(d =>
                diasEspanol.ContainsKey(d) ? diasEspanol[d] : d
            ).ToList();

            if (diasTraducidos.Count == 5 &&
                diasTraducidos.Contains("Lunes") &&
                diasTraducidos.Contains("Viernes"))
                return "Lunes a Viernes";

            return string.Join(", ", diasTraducidos);
        }

        private void ActualizarUIEstadisticas(EstadisticasCumplimientoUI estadisticas,
                                            ResumenIntentos resumenIntentos,
                                            DistribucionDescansos distribucionDescansos)
        {
            // 1. Bloque de Trabajo
            LblHorarioTrabajo.Text = estadisticas.HorarioTrabajo;
            LblIntentosTrabajo.Text = $"Intentaste ingresar {estadisticas.IntentosTrabajo} {(estadisticas.IntentosTrabajo == 1 ? "vez" : "veces")} a una aplicación.";

            // 2. Bloque de Estudio
            LblHorarioEstudio.Text = estadisticas.HorarioEstudio;
            LblIntentosEstudio.Text = $"Intentaste ingresar {estadisticas.IntentosEstudio} {(estadisticas.IntentosEstudio == 1 ? "vez" : "veces")} a una aplicación.";

            // 3. Porcentaje de cumplimiento
            LblCumplimiento.Text = $"Cumpliste el {estadisticas.PorcentajeCumplimiento}% de tus bloques de concentración esta semana.";
            BarraConcentracion.Progress = estadisticas.PorcentajeCumplimiento / 100.0;

            // 4. Gráfico de intentos por día
            ActualizarGraficoIntentos(resumenIntentos);

            // 5. Gráfico de descansos por hora
            ActualizarGraficoDescansos(distribucionDescansos);
        }

        private void ActualizarGraficoIntentos(ResumenIntentos resumenIntentos)
        {
            // Limpiar barras existentes
            BarrasIntentos.Children.Clear();

            // Usar datos reales o datos de ejemplo
            Dictionary<string, int> intentosPorDia;
            int totalIntentos;

            if (resumenIntentos?.IntentosPorDia != null && resumenIntentos.IntentosPorDia.Any())
            {
                // Convertir DayOfWeek a español
                var diasTraducidos = new Dictionary<DayOfWeek, string>
                {
                    {DayOfWeek.Monday, "Lun"}, {DayOfWeek.Tuesday, "Mar"},
                    {DayOfWeek.Wednesday, "Mié"}, {DayOfWeek.Thursday, "Jue"},
                    {DayOfWeek.Friday, "Vie"}, {DayOfWeek.Saturday, "Sáb"},
                    {DayOfWeek.Sunday, "Dom"}
                };

                intentosPorDia = resumenIntentos.IntentosPorDia
                    .ToDictionary(kvp => diasTraducidos[kvp.Key], kvp => kvp.Value);

                totalIntentos = resumenIntentos.TotalSemanal;

                if (!string.IsNullOrEmpty(resumenIntentos.MensajeMotivador))
                {
                    LblResumenIntentos.Text = $"Intentaste entrar {totalIntentos} veces esta semana. {resumenIntentos.MensajeMotivador}";
                }
                else
                {
                    LblResumenIntentos.Text = $"Intentaste entrar {totalIntentos} veces esta semana. ¡Cada intento es una oportunidad de mejorar tu enfoque!";
                }
            }
            else
            {
                // Datos de ejemplo
                intentosPorDia = new Dictionary<string, int>
                {
                    {"Lun", 0}, {"Mar", 0}, {"Mié", 0}, {"Jue", 0}, {"Vie", 0}, {"Sáb", 0}, {"Dom", 0}
                };
                totalIntentos = intentosPorDia.Values.Sum();
                //LblResumenIntentos.Text = $"Intentaste entrar {totalIntentos} veces esta semana. ¡Cada intento es una oportunidad de mejorar tu enfoque!";
                LblResumenIntentos.Text = "Necesitamos ver más tu uso en la app para generar las estadísticas.";
            }

            // Crear barras para cada día
            var dias = new[] { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };

            foreach (var dia in dias)
            {
                var intentos = intentosPorDia.ContainsKey(dia) ? intentosPorDia[dia] : 0;
                var altura = Math.Max(10, intentos * 20); // Mínimo 10 de altura, escala de 20px por intento

                var barra = new BoxView
                {
                    HeightRequest = altura,
                    WidthRequest = 12,
                    BackgroundColor = Color.FromArgb("#7B61FF"),
                    VerticalOptions = LayoutOptions.End,
                    CornerRadius = 6
                };

                BarrasIntentos.Children.Add(barra);
            }
        }

        private void ActualizarGraficoDescansos(DistribucionDescansos distribucionDescansos)
        {
            // Limpiar ejes existentes
            EjeHoras.Children.Clear();
            BarrasDescansos.Children.Clear();

            Dictionary<int, int> descansosPorHora;

            if (distribucionDescansos?.FrecuenciaPorHora != null && distribucionDescansos.FrecuenciaPorHora.Any())
            {
                descansosPorHora = distribucionDescansos.FrecuenciaPorHora;

                if (!string.IsNullOrEmpty(distribucionDescansos.Consejo))
                {
                    LblAnalisisDescansos.Text = distribucionDescansos.Consejo;
                }
                else if (distribucionDescansos.HorasConcentracion != null && distribucionDescansos.HorasConcentracion.Count >= 2)
                {
                    LblAnalisisDescansos.Text = $"Tus descansos se concentran entre las {distribucionDescansos.HorasConcentracion[0]} y {distribucionDescansos.HorasConcentracion[1]} hs.";
                }
                else
                {
                    LblAnalisisDescansos.Text = "Tus descansos se concentran entre las 15 y 17 hs.";
                }
            }
            else
            {
                // Datos de ejemplo
                descansosPorHora = new Dictionary<int, int>
                {
                    {8, 1}, {9, 0}, {10, 2}, {11, 1}, {12, 3}, {13, 2}, {14, 1}, {15, 4}, {16, 5}, {17, 3}, {18, 1}, {19, 0}, {20, 0}
                };
                LblAnalisisDescansos.Text = "Tus descansos se concentran entre las 15 y 17 hs.";
            }

            // Crear eje de horas
            for (int hora = 8; hora <= 20; hora++)
            {
                var label = new Label
                {
                    Text = hora.ToString(),
                    FontSize = 10,
                    TextColor = Color.FromArgb("#6B7280"),
                    WidthRequest = 20,
                    HorizontalTextAlignment = TextAlignment.Center
                };
                EjeHoras.Children.Add(label);
            }

            // Crear barras de descansos
            for (int hora = 8; hora <= 20; hora++)
            {
                var descansos = descansosPorHora.ContainsKey(hora) ? descansosPorHora[hora] : 0;
                var altura = Math.Max(4, descansos * 6);

                var barra = new BoxView
                {
                    HeightRequest = altura,
                    WidthRequest = 8,
                    BackgroundColor = Color.FromArgb("#7B61FF"),
                    VerticalOptions = LayoutOptions.End,
                    CornerRadius = 4
                };

                BarrasDescansos.Children.Add(barra);
            }
        }

        private void CargarDatosEjemplo()
        {
            var estadisticasEjemplo = new EstadisticasCumplimientoUI
            {
                HorarioTrabajo = "Lunes a Viernes • 9AM - 5PM",
                HorarioEstudio = "Lunes a Viernes • 6PM - 7PM",
                IntentosTrabajo = 1,
                IntentosEstudio = 3,
                PorcentajeCumplimiento = 82
            };

            var resumenEjemplo = new ResumenIntentos
            {
                TotalSemanal = 13,
                IntentosPorDia = new Dictionary<DayOfWeek, int>
                {
                    {DayOfWeek.Monday, 2}, {DayOfWeek.Tuesday, 3}, {DayOfWeek.Wednesday, 1},
                    {DayOfWeek.Thursday, 4}, {DayOfWeek.Friday, 2}, {DayOfWeek.Saturday, 0},
                    {DayOfWeek.Sunday, 1}
                },
                MensajeMotivador = "¡Cada intento es una oportunidad de mejorar tu enfoque!"
            };

            var descansosEjemplo = new DistribucionDescansos
            {
                FrecuenciaPorHora = new Dictionary<int, int>
                {
                    {8, 1}, {9, 0}, {10, 2}, {11, 1}, {12, 3}, {13, 2}, {14, 1},
                    {15, 4}, {16, 5}, {17, 3}, {18, 1}, {19, 0}, {20, 0}
                },
                Consejo = "Tus descansos se concentran entre las 15 y 17 hs."
            };

            ActualizarUIEstadisticas(estadisticasEjemplo, resumenEjemplo, descansosEjemplo);
        }

        // Clase DTO para la UI
        public class EstadisticasCumplimientoUI
        {
            public string HorarioTrabajo { get; set; }
            public string HorarioEstudio { get; set; }
            public int IntentosTrabajo { get; set; }
            public int IntentosEstudio { get; set; }
            public int PorcentajeCumplimiento { get; set; }
        }

        // Métodos de navegación
        private async void OnHomeIconTapped(object sender, EventArgs e) => await Navigation.PushAsync(new HomePage());
        private async void IrAEstablecerEnfoque(object sender, EventArgs e) => await Navigation.PushAsync(new EstablecerEnfoquePage());
        private async void IrAMinijuegos(object sender, EventArgs e) => await Navigation.PushAsync(new MinijuegosPage());
        private async void IrAMisEstadisticas(object sender, EventArgs e) => await Navigation.PushAsync(new EstadisticasPage());
        private async void OnFabPlusTapped(object sender, TappedEventArgs e) => await Navigation.PushAsync(new SuperFocusPage());
        private async void IrAMiPerfil(object sender, TappedEventArgs e) => await Navigation.PushAsync(new PerfilPage());
        private async void IrARekoPlus(object sender, TappedEventArgs e) => await Navigation.PushAsync(new PerfilPage());
    }
}
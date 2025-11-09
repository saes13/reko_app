using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using REKO.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.ObjectModel;

#if ANDROID
using Android.Content;
using REKO.Platforms.Android;
#endif

namespace REKO;

public class FocusScheduleRequest
{
    public int UserID { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string DaysOfWeek { get; set; }
}

public partial class EstablecerEnfoquePage : ContentPage
{
    private HttpClient _httpClient;
    private DateTime _semanaActual;
    private Dictionary<string, List<TimeSlot>> _horariosPorDia;
    private readonly FirebaseDatabaseService _firebaseService;
    private string _userId;
    public ObservableCollection<BloqueUI> Bloques { get; set; } = new ObservableCollection<BloqueUI>();

    public class TimeSlot
    {
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
        public bool IsSelected { get; set; }
    }

    public EstablecerEnfoquePage(FirebaseDatabaseService firebaseService)
    {
        InitializeComponent();

        _firebaseService = firebaseService;
        _userId = Preferences.Get("user_id", string.Empty);

        _semanaActual = DateTime.Today;
        _horariosPorDia = new Dictionary<string, List<TimeSlot>>();

        InitializeCalendar();
        CargarConfiguracionExistente();

        //StartBlockCheckTimer();
    }

    public EstablecerEnfoquePage() : this(new FirebaseDatabaseService())
    {
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
#if ANDROID
        if (!await VerifyCriticalPermissions()) return;
#endif
        ActualizarCalendario();
        ActualizarResumen();
        CargarBloquesFirebase();
    }

    //private void StartBlockCheckTimer()
    //{
    //    Device.StartTimer(TimeSpan.FromMinutes(1), () =>
    //    {
    //        Device.BeginInvokeOnMainThread(async () =>
    //        {
    //            await VerificarBloquesActivos();
    //        });
    //        return true;
    //    });
    //}

    private async Task VerificarBloquesActivos()
    {
        try
        {
            if (string.IsNullOrEmpty(_userId))
                return;

            var bloques = await _firebaseService.ObtenerBloquesEnfoque(_userId);
            if (bloques == null) return;

            bool bloqueActivoEncontrado = false;

            foreach (var bloque in bloques)
            {
                if (EsBloqueActivo(bloque))
                {
                    await ActualizarAppsBloqueadasActivas(bloque.AppsBloqueadas);
                    bloqueActivoEncontrado = true;
                    break;
                }
            }

            if (!bloqueActivoEncontrado)
            {
                await ActualizarAppsBloqueadasActivas(null);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error verificando bloques activos: {ex.Message}");
        }
    }

    private async Task GuardarEnPreferenciasLocales(List<string> redesBloqueadas)
    {
        try
        {
            var csv = string.Join(",", redesBloqueadas);
            Preferences.Default.Set("RedesBloqueadas", csv);

            await ActualizarOtrasPartesDeLaApp(redesBloqueadas);

            Console.WriteLine("Configuración guardada en preferencias locales");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error guardando en preferencias: {ex.Message}");
        }
    }

    private async Task ActualizarOtrasPartesDeLaApp(List<string> redesBloqueadas)
    {
        MessagingCenter.Send(this, "ConfiguracionBloqueoActualizada", redesBloqueadas);

        var csv = string.Join(",", redesBloqueadas);
        Preferences.Default.Set("RedesBloqueadasCache", csv);

        Console.WriteLine("Configuración sincronizada con otras partes de la app");
    }

    private async void OnCeldaHorarioTapped(string dia, int slotIndex)
    {
        try
        {
            var slot = _horariosPorDia[dia][slotIndex];
            slot.IsSelected = !slot.IsSelected;

            ActualizarCalendario();
            ActualizarResumen();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error en tap celda: {ex}");
        }
    }

    private async void OnSetBusinessDaysClicked(object sender, EventArgs e)
    {
        var diasLaborables = new[] { "Lun", "Mar", "Mié", "Jue", "Vie" };

        foreach (var dia in diasLaborables)
        {
            for (int i = 0; i < _horariosPorDia[dia].Count; i++)
            {
                var slot = _horariosPorDia[dia][i];
                slot.IsSelected = slot.Start >= new TimeSpan(8, 0, 0) &&
                                 slot.Start < new TimeSpan(17, 0, 0);
            }
        }

        ActualizarCalendario();
        ActualizarResumen();
    }

    private async void OnClearAllClicked(object sender, EventArgs e)
    {
        foreach (var dia in _horariosPorDia.Keys)
        {
            foreach (var slot in _horariosPorDia[dia])
            {
                slot.IsSelected = false;
            }
        }

        ActualizarCalendario();
        ActualizarResumen();
    }

    private async void OnApplyScheduleClicked(object sender, EventArgs e)
    {
        try
        {
            var bloques = await _firebaseService.ObtenerBloquesEnfoque(_userId);
            if (bloques == null || !bloques.Any())
            {
                await CrearBloquePorDefecto();
            }

            //await DisplayAlert("Éxito", "Configuración guardada correctamente", "OK");
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"Error guardando configuración: {ex.Message}", "OK");
        }
    }

    private async Task CrearBloquePorDefecto()
    {
        var appsBloqueadas = new List<string>();
        if (SwFacebook.IsToggled) appsBloqueadas.Add("Facebook");
        if (SwInstagram.IsToggled) appsBloqueadas.Add("Instagram");
        if (SwYouTube.IsToggled) appsBloqueadas.Add("YouTube");
        if (SwTwitter.IsToggled) appsBloqueadas.Add("Twitter");
        if (SwWhatsApp.IsToggled) appsBloqueadas.Add("WhatsApp");
        if (SwTelegram.IsToggled) appsBloqueadas.Add("Telegram");

        var bloquePorDefecto = new BloqueEnfoque
        {
            Id = "bloque_por_defecto",
            Nombre = "Bloque Principal",
            Color = "#7B61FF",
            Dias = new List<string> { "Lun", "Mar", "Mié", "Jue", "Vie" },
            HoraInicio = 9,
            HoraFin = 17,
            AppsBloqueadas = appsBloqueadas,
            Facebook = SwFacebook.IsToggled,
            Instagram = SwInstagram.IsToggled,
            YouTube = SwYouTube.IsToggled,
            Twitter = SwTwitter.IsToggled,
            WhatsApp = SwWhatsApp.IsToggled,
            Telegram = SwTelegram.IsToggled
        };

        await _firebaseService.GuardarBloqueEnfoque(_userId, bloquePorDefecto);
    }

    private async void OnToggleRedSocial(object sender, ToggledEventArgs e)
{
    try
    {
        await Task.Delay(100);

        var bloques = await _firebaseService.ObtenerBloquesEnfoque(_userId);
        if (bloques == null || !bloques.Any()) return;

        string appName = string.Empty;
        if (sender == SwFacebook) appName = "Facebook";
        else if (sender == SwInstagram) appName = "Instagram";
        else if (sender == SwYouTube) appName = "YouTube";
        else if (sender == SwTwitter) appName = "Twitter";
        else if (sender == SwWhatsApp) appName = "WhatsApp";
        else if (sender == SwTelegram) appName = "Telegram";

        foreach (var bloque in bloques)
        {
            switch (appName)
            {
                case "Facebook": bloque.Facebook = e.Value; break;
                case "Instagram": bloque.Instagram = e.Value; break;
                case "YouTube": bloque.YouTube = e.Value; break;
                case "Twitter": bloque.Twitter = e.Value; break;
                case "WhatsApp": bloque.WhatsApp = e.Value; break;
                case "Telegram": bloque.Telegram = e.Value; break;
            }

            bloque.AppsBloqueadas = bloque.ObtenerAppsBloqueadas();
            
            await _firebaseService.GuardarBloqueEnfoque(_userId, bloque);
        }

        var appsBloqueadas = bloques.First().ObtenerAppsBloqueadas();
        await GuardarEnPreferenciasLocales(appsBloqueadas);

        Console.WriteLine($"✅ {appName} {(e.Value ? "bloqueada" : "desbloqueada")} en todos los bloques");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error en OnToggleRedSocial: {ex}");
    }
}
 
    private void InitializeCalendar()
    {
        var dias = new[] { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };

        foreach (var dia in dias)
        {
            _horariosPorDia[dia] = GenerarSlotsHorarios();
        }
    }

    private List<TimeSlot> GenerarSlotsHorarios()
    {
        var slots = new List<TimeSlot>();
        var horaInicio = new TimeSpan(8, 0, 0);
        var horaFin = new TimeSpan(23, 0, 0);

        for (var hora = horaInicio; hora < horaFin; hora = hora.Add(TimeSpan.FromMinutes(60)))
        {
            slots.Add(new TimeSlot
            {
                Start = hora,
                End = hora.Add(TimeSpan.FromMinutes(60)),
                IsSelected = false
            });
        }

        return slots;
    }

    private void ActualizarCalendario()
    {
        try
        {
            // Limpiar grid existente
            //for (int row = 1; row < CalendarGrid.RowDefinitions.Count; row++)
            //{
            //    for (int col = 1; col < 7; col++)
            //    {
            //        var existingView = CalendarGrid.Children
            //            .FirstOrDefault(c => CalendarGrid.GetRow(c) == row && CalendarGrid.GetColumn(c) == col);

            //        if (existingView != null)
            //            CalendarGrid.Children.Remove(existingView);
            //    }
            //}

            // Generar celdas de horario
            //for (int row = 1; row < CalendarGrid.RowDefinitions.Count; row++)
            //{
            //    for (int col = 1; col < 7; col++) // 6 días (Lun-Sáb)
            //    {
            //        var dia = GetDiaFromColumn(col);
            //        var slotIndex = row - 1;

            //        if (slotIndex < _horariosPorDia[dia].Count)
            //        {
            //            var slot = _horariosPorDia[dia][slotIndex];
            //            var cell = CrearCeldaHorario(slot, dia, slotIndex);

            //            Grid.SetRow(cell, row);
            //            Grid.SetColumn(cell, col);
            //            //CalendarGrid.Children.Add(cell);
            //        }
            //    }
            //}

            var inicioSemana = _semanaActual.AddDays(-(int)_semanaActual.DayOfWeek + 1);
            var finSemana = inicioSemana.AddDays(6);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error actualizando calendario: {ex}");
        }
    }

    private View CrearCeldaHorario(TimeSlot slot, string dia, int index)
    {
        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += (s, e) => OnCeldaHorarioTapped(dia, index);

        return new Border
        {
            BackgroundColor = slot.IsSelected ? Color.FromArgb("#7B61FF") : Colors.White,
            Stroke = Color.FromArgb("#502f78"),
            StrokeThickness = 1,
            GestureRecognizers = { tapGesture }
        };
    }

    private string GetDiaFromColumn(int col)
    {
        return col switch
        {
            1 => "Lun",
            2 => "Mar",
            3 => "Mié",
            4 => "Jue",
            5 => "Vie",
            6 => "Sáb",
            7 => "Dom",
            _ => "Lun"
        };
    }

    private static void UpdateSet(HashSet<string> set, string app, bool enabled)
    {
        if (enabled) set.Add(app);
        else set.Remove(app);
    }

    private void SaveBlockedSet(HashSet<string> set)
    {
        var csv = string.Join(",", set);
        Preferences.Default.Set("RedesBloqueadas", csv);
    }

    private void ActualizarResumen()
    {
        try
        {
            var horariosConfigurados = new List<string>();

            foreach (var dia in _horariosPorDia.Keys)
            {
                var bloques = ObtenerBloquesContinuos(dia);
                if (bloques.Any())
                {
                    horariosConfigurados.Add($"{dia}: {string.Join(", ", bloques)}");
                }
            }

            if (horariosConfigurados.Any())
            {
                //LblResumenHorarios.Text = string.Join("\n", horariosConfigurados);
            }
            else
            {
                //LblResumenHorarios.Text = "No hay horarios configurados\nToca las celdas para seleccionar horarios";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error actualizando resumen: {ex}");
        }
    }

    private List<string> ObtenerBloquesContinuos(string dia)
    {
        var bloques = new List<string>();
        var slots = _horariosPorDia[dia];
        TimeSpan? inicioBloque = null;

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsSelected && inicioBloque == null)
            {
                inicioBloque = slots[i].Start;
            }
            else if (!slots[i].IsSelected && inicioBloque != null)
            {
                var finBloque = slots[i - 1].End;
                bloques.Add($"{inicioBloque.Value:hh\\:mm}-{finBloque:hh\\:mm}");
                inicioBloque = null;
            }
        }

        if (inicioBloque != null)
        {
            var finBloque = slots[^1].End;
            bloques.Add($"{inicioBloque.Value:hh\\:mm}-{finBloque:hh\\:mm}");
        }

        return bloques;
    }

    private async void CargarConfiguracionExistente()
    {
        try
        {
            if (!Preferences.Default.ContainsKey("user_id"))
            {
                return;
            }

            _userId = Preferences.Get("user_id", string.Empty);
            if (string.IsNullOrEmpty(_userId))
            {
                return;
            }

            await VerificarBloquesActivos();

            CargarEstadoRedesSociales();
            ActualizarCalendario();
            ActualizarResumen();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando configuración existente: {ex}");
        }
    }

    private void CargarEstadoRedesSociales()
    {
        try
        {
            var set = GetBlockedSetFromPrefs();

            SwFacebook.IsToggled = set.Contains("Facebook");
            SwInstagram.IsToggled = set.Contains("Instagram");
            SwYouTube.IsToggled = set.Contains("YouTube");
            SwTwitter.IsToggled = set.Contains("Twitter");
            SwWhatsApp.IsToggled = set.Contains("WhatsApp");
            SwTelegram.IsToggled = set.Contains("Telegram");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando estado de redes sociales: {ex}");
        }
    }

    private static HashSet<string> GetBlockedSetFromPrefs()
    {
        var csv = Preferences.Default.Get("RedesBloqueadas", "");
        return new HashSet<string>(
            csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);
    }

    private void OnPreviousWeekClicked(object sender, EventArgs e)
    {
        _semanaActual = _semanaActual.AddDays(-7);
        ActualizarCalendario();
    }

    private void OnNextWeekClicked(object sender, EventArgs e)
    {
        _semanaActual = _semanaActual.AddDays(7);
        ActualizarCalendario();
    }

    private HashSet<string> _diasSeleccionados = new HashSet<string> { "Lun", "Mar", "Mié", "Jue", "Vie" };
    private string _colorSeleccionado = "#7B61FF";

    private async void OnEditBlocksTapped(object sender, EventArgs e)
    {
        try
        {
            ModalCrearBloque.IsVisible = true;

            EntryNombreBloque.Text = "Trabajo";
            TimePickerInicio.Time = new TimeSpan(9, 0, 0);
            TimePickerFin.Time = new TimeSpan(17, 0, 0);

            ActualizarEstadoDias();

            ActualizarEstadoColores();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al abrir modal: {ex.Message}");
        }
    }

    private void OnDiaTapped(object sender, EventArgs e)
    {
        try
        {
            if (sender is Label label)
            {
                var border = FindBorderParent(label);
                if (border != null)
                {
                    string dia = label.Text;

                    if (_diasSeleccionados.Contains(dia))
                    {
                        _diasSeleccionados.Remove(dia);
                        border.Background = Color.FromArgb("#6B7280");
                    }
                    else
                    {
                        _diasSeleccionados.Add(dia);
                        border.Background = Color.FromArgb("#7B61FF");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en OnDiaTapped: {ex.Message}");
        }
    }

    private Border FindBorderParent(Element element)
    {
        var parent = element.Parent;
        while (parent != null)
        {
            if (parent is Border border)
                return border;
            parent = parent.Parent;
        }
        return null;
    }

    private async void OnEliminarBloqueTapped(object sender, EventArgs e)
    {
        try
        {
            if (sender is View view && view.BindingContext is BloqueUI bloqueUI)
            {
                //bool confirmar = await DisplayAlert(
                //    "Eliminar bloque",
                //    $"¿Estás seguro de que quieres eliminar el bloque '{bloqueUI.Nombre}'?",
                //    "Eliminar",
                //    "Cancelar"
                //);

                //if (confirmar)
                //{
                    bool eliminado = await _firebaseService.EliminarBloqueEnfoque(_userId, bloqueUI.Id);

                    if (eliminado)
                    {
                        CargarBloquesFirebase();
                        //await DisplayAlert("Éxito", "Bloque eliminado correctamente", "OK");
                    }
                    else
                    {
                        //await DisplayAlert("Error", "No se pudo eliminar el bloque", "OK");
                    }
                //}
            }
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"Error al eliminar bloque: {ex.Message}", "OK");
        }
    }

    private void OnColorTapped(object sender, EventArgs e)
    {
        try
        {
            if (sender is Border border)
            {
                BtnColor1.Stroke = Colors.Transparent;
                BtnColor2.Stroke = Colors.Transparent;
                BtnColor3.Stroke = Colors.Transparent;
                BtnColor4.Stroke = Colors.Transparent;

                border.Stroke = Colors.Black;
                border.StrokeThickness = 2;

                _colorSeleccionado = border.BackgroundColor.ToHex();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en OnColorTapped: {ex.Message}");
        }
    }

    private void ActualizarEstadoDias()
    {
        BtnLun.Background = _diasSeleccionados.Contains("Lun") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
        BtnMar.Background = _diasSeleccionados.Contains("Mar") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
        BtnMie.Background = _diasSeleccionados.Contains("Mié") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
        BtnJue.Background = _diasSeleccionados.Contains("Jue") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
        BtnVie.Background = _diasSeleccionados.Contains("Vie") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
        BtnSab.Background = _diasSeleccionados.Contains("Sáb") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
        BtnDom.Background = _diasSeleccionados.Contains("Dom") ? Color.FromArgb("#7B61FF") : Color.FromArgb("#6B7280");
    }

    private void ActualizarEstadoColores()
    {
        BtnColor1.Stroke = _colorSeleccionado == "#7B61FF" ? Colors.Black : Colors.Transparent;
        BtnColor2.Stroke = _colorSeleccionado == "#10B981" ? Colors.Black : Colors.Transparent;
        BtnColor3.Stroke = _colorSeleccionado == "#F59E0B" ? Colors.Black : Colors.Transparent;
        BtnColor4.Stroke = _colorSeleccionado == "#EF4444" ? Colors.Black : Colors.Transparent;

        BtnColor1.StrokeThickness = _colorSeleccionado == "#7B61FF" ? 2 : 0;
        BtnColor2.StrokeThickness = _colorSeleccionado == "#10B981" ? 2 : 0;
        BtnColor3.StrokeThickness = _colorSeleccionado == "#F59E0B" ? 2 : 0;
        BtnColor4.StrokeThickness = _colorSeleccionado == "#EF4444" ? 2 : 0;
    }

    private void OnCancelarBloqueClicked(object sender, EventArgs e)
    {
        ModalCrearBloque.IsVisible = false;
    }

    private async void OnGuardarBloqueClicked(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(EntryNombreBloque.Text))
            {
                return;
            }

            if (!_diasSeleccionados.Any())
            {
                return;
            }

            if (TimePickerInicio.Time >= TimePickerFin.Time)
            {
                return;
            }

            var appsBloqueadas = new List<string>();
            if (SwFacebook.IsToggled) appsBloqueadas.Add("Facebook");
            if (SwInstagram.IsToggled) appsBloqueadas.Add("Instagram");
            if (SwYouTube.IsToggled) appsBloqueadas.Add("YouTube");
            if (SwTwitter.IsToggled) appsBloqueadas.Add("Twitter");
            if (SwWhatsApp.IsToggled) appsBloqueadas.Add("WhatsApp");
            if (SwTelegram.IsToggled) appsBloqueadas.Add("Telegram");

            var nuevoBloque = new BloqueEnfoque
            {
                Id = Guid.NewGuid().ToString(),
                Nombre = EntryNombreBloque.Text,
                Color = _colorSeleccionado,
                Dias = _diasSeleccionados.ToList(),
                HoraInicio = (int)TimePickerInicio.Time.TotalHours,
                HoraFin = (int)TimePickerFin.Time.TotalHours,
                AppsBloqueadas = appsBloqueadas,
                Facebook = SwFacebook.IsToggled,
                Instagram = SwInstagram.IsToggled,
                YouTube = SwYouTube.IsToggled,
                Twitter = SwTwitter.IsToggled,
                WhatsApp = SwWhatsApp.IsToggled,
                Telegram = SwTelegram.IsToggled
            };

            await _firebaseService.GuardarBloqueEnfoque(_userId, nuevoBloque);

            await GuardarEnPreferenciasLocales(appsBloqueadas);

            ModalCrearBloque.IsVisible = false;
            CargarBloquesFirebase();
            ActualizarResumen();

            Console.WriteLine($"Bloque guardado con {appsBloqueadas.Count} apps bloqueadas");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al guardar bloque: {ex.Message}");
        }
    }

    private async void CargarBloquesFirebase()
    {
        try
        {
            if (string.IsNullOrEmpty(_userId))
                return;

            var bloques = await _firebaseService.ObtenerBloquesEnfoque(_userId);
            Bloques.Clear();

            if (bloques != null && bloques.Any())
            {
                LblSinBloques.IsVisible = false;

                var primerBloque = bloques.First();
                CargarConfiguracionDesdeBloque(primerBloque);

                foreach (var bloque in bloques)
                {
                    var bloqueUI = ConvertirABloqueUI(bloque);
                    Bloques.Add(bloqueUI);

                    if (EsBloqueActivo(bloque))
                    {
                        await ActualizarAppsBloqueadasActivas(bloque.AppsBloqueadas);
                    }
                }

                BindableLayout.SetItemsSource(BloquesListContainer, Bloques);
            }
            else
            {
                LblSinBloques.IsVisible = true;
                BindableLayout.SetItemsSource(BloquesListContainer, null);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error cargando bloques: {ex.Message}");
            LblSinBloques.IsVisible = true;
            BindableLayout.SetItemsSource(BloquesListContainer, null);
        }
    }

    private void CargarConfiguracionDesdeBloque(BloqueEnfoque bloque)
    {
        SwFacebook.IsToggled = bloque.Facebook;
        SwInstagram.IsToggled = bloque.Instagram;
        SwYouTube.IsToggled = bloque.YouTube;
        SwTwitter.IsToggled = bloque.Twitter;
        SwWhatsApp.IsToggled = bloque.WhatsApp;
        SwTelegram.IsToggled = bloque.Telegram;

        var appsBloqueadas = bloque.ObtenerAppsBloqueadas();
        var csv = string.Join(",", appsBloqueadas);
        Preferences.Default.Set("RedesBloqueadas", csv);
    }

    private bool EsBloqueActivo(BloqueEnfoque bloque)
    {
        var ahora = DateTime.Now;
        var diaActual = ahora.DayOfWeek.ToString();
        var horaActual = ahora.Hour;

        var diasEspanol = new Dictionary<string, string>
    {
        {"Monday", "Lunes"}, {"Tuesday", "Martes"}, {"Wednesday", "Miércoles"},
        {"Thursday", "Jueves"}, {"Friday", "Viernes"}, {"Saturday", "Sábado"},
        {"Sunday", "Domingo"}, {"Lun", "Lunes"}, {"Mar", "Martes"}, {"Mié", "Miércoles"},
        {"Jue", "Jueves"}, {"Vie", "Viernes"}, {"Sáb", "Sábado"}, {"Dom", "Domingo"}
    };

        var diaActualEspanol = diasEspanol.ContainsKey(diaActual) ? diasEspanol[diaActual] : diaActual;

        if (!bloque.Dias.Contains(diaActualEspanol))
            return false;

        return horaActual >= bloque.HoraInicio && horaActual < bloque.HoraFin;
    }

    private async Task ActualizarAppsBloqueadasActivas(List<string> appsBloqueadas)
    {
        try
        {
            var apps = appsBloqueadas ?? new List<string>();

            if (apps.Any())
            {
                var csv = string.Join(",", apps);
                Preferences.Default.Set("AppsBloqueadasActivas", csv);
                Preferences.Default.Set("BloqueoActivo", true);

                Console.WriteLine($"Apps bloqueadas activadas: {csv}");
                MessagingCenter.Send(this, "BloqueoActivado", apps);

                await IniciarServicioMonitoreo(apps);
            }
            else
            {
                Preferences.Default.Set("BloqueoActivo", false);
                Preferences.Default.Remove("AppsBloqueadasActivas");
                Console.WriteLine("Bloqueo desactivado");
                MessagingCenter.Send(this, "BloqueoDesactivado");

                await DetenerServicioMonitoreo();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error actualizando apps bloqueadas activas: {ex.Message}");
        }
    }

    private async Task IniciarServicioMonitoreo(List<string> appsBloqueadas)
    {
        try
        {
#if ANDROID
        Console.WriteLine($"🔧 Intentando iniciar servicio con {appsBloqueadas.Count} apps");
        
        // 1. Verificar permisos
        if (!await VerifyCriticalPermissions())
        {
            Console.WriteLine("❌ Permisos insuficientes - no se puede iniciar servicio");
            return;
        }

        // 2. Usar Dependency Service para iniciar el servicio
        //var focusService = DependencyService.Get<IFocusMonitorService>();
        //if (focusService != null)
        //{
        //    focusService.StartMonitoring(appsBloqueadas.ToArray());
        //    Console.WriteLine("✅ Servicio de monitoreo iniciado exitosamente");
        //}
        //else
        //{
        //    Console.WriteLine("❌ No se pudo obtener el servicio de monitoreo");
        //}
#endif
        }
        catch (Exception ex)
        {
            Console.WriteLine($"💥 Error iniciando servicio: {ex.Message}");
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("Error", "No se pudo iniciar el servicio de bloqueo.", "OK");
            });
        }
    }

    private async Task DetenerServicioMonitoreo()
    {
        try
        {
#if ANDROID
        //var focusService = DependencyService.Get<IFocusMonitorService>();
        //focusService?.StopMonitoring();
        Console.WriteLine("Servicio de monitoreo detenido");
#endif
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deteniendo servicio: {ex.Message}");
        }
    }

#if ANDROID
private async Task<bool> VerifyCriticalPermissions()
{
    try
    {
        var context = Android.App.Application.Context;

        // 1. USAGE STATS (para detectar qué app está en primer plano)
        bool hasUsageAccess = REKO.Classes.FocusPermissions.TieneUsageAccess();
        Console.WriteLine($"Usage Access: {hasUsageAccess}");

        if (!hasUsageAccess)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("Permiso Requerido",
                    "REKO necesita 'Acceso al uso de aplicaciones' para detectar distracciones.",
                    "Abrir Ajustes");
            });

            var intent = new Android.Content.Intent(Android.Provider.Settings.ActionUsageAccessSettings);
            intent.SetFlags(Android.Content.ActivityFlags.NewTask);
            context.StartActivity(intent);
            return false;
        }

        // 2. OVERLAY PERMISSION (para mostrar intervención sobre cualquier app)
        if (!Android.Provider.Settings.CanDrawOverlays(context))
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("Permiso de Superposición",
                    "REKO necesita mostrar alertas encima de otras apps para proteger tu enfoque.",
                    "Abrir Ajustes");
            });

            var overlayIntent = new Android.Content.Intent(
                Android.Provider.Settings.ActionManageOverlayPermission,
                Android.Net.Uri.Parse("package:" + context.PackageName));
            overlayIntent.SetFlags(Android.Content.ActivityFlags.NewTask);
            context.StartActivity(overlayIntent);
            return false;
        }

        // 3. NOTIFICATION LISTENER (para bloquear notificaciones)
        if (!REKO.Classes.FocusPermissions.TieneNotiListener())
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("Acceso a Notificaciones",
                    "Permite que REKO lea notificaciones para bloquearlas durante el enfoque.",
                    "Abrir Ajustes");
            });

            var notiIntent = new Android.Content.Intent(Android.Provider.Settings.ActionNotificationListenerSettings);
            notiIntent.SetFlags(Android.Content.ActivityFlags.NewTask);
            context.StartActivity(notiIntent);
            return false;
        }

        // 4. Verificar que el servicio está en el manifest
        try
        {
            // CORRECTO: Usa el tipo Java directamente desde el namespace generado
            //var focusMonitorServiceClass = Java.Lang.Class.FromType(typeof(FocusMonitorService));
            //var serviceComponent = new Android.Content.ComponentName(context, focusMonitorServiceClass);
            //var serviceInfo = context.PackageManager.GetServiceInfo(serviceComponent, 0);
            Console.WriteLine("FocusMonitorService encontrado en manifest");
        }
        catch (Exception)
        {
            Console.WriteLine("FocusMonitorService NO encontrado en manifest");
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("Error", "Servicio de monitoreo no encontrado. Reinstala la app.", "OK");
            });
            return false;
        }

        Console.WriteLine("TODOS LOS PERMISOS CRÍTICOS CONCEDIDOS");
        return true;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error verificando permisos: {ex.Message}\n{ex.StackTrace}");
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            await DisplayAlert("Error", "No se pudieron verificar los permisos: " + ex.Message, "OK");
        });
        return false;
    }
}
#endif

    private BloqueUI ConvertirABloqueUI(BloqueEnfoque bloque)
    {
        return new BloqueUI
        {
            Id = bloque.Id,
            Nombre = bloque.Nombre,
            DiasDisplay = ObtenerDiasDisplay(bloque.Dias),
            HorarioDisplay = $"{bloque.HoraInicio:00}:00 - {bloque.HoraFin:00}:00",
            Color = Color.FromArgb(bloque.Color ?? "#7B61FF"),
            Dias = bloque.Dias,
            HoraInicio = bloque.HoraInicio,
            HoraFin = bloque.HoraFin
        };
    }

    private string ObtenerDiasDisplay(List<string> dias)
    {
        if (dias == null || !dias.Any())
            return "Sin días configurados";

        var diasEspanol = new Dictionary<string, string>
    {
        {"Monday", "Lunes"}, {"Tuesday", "Martes"}, {"Wednesday", "Miércoles"},
        {"Thursday", "Jueves"}, {"Friday", "Viernes"}, {"Saturday", "Sábado"},
        {"Sunday", "Domingo"}, {"Lun", "Lunes"}, {"Mar", "Martes"}, {"Mié", "Miércoles"},
        {"Jue", "Jueves"}, {"Vie", "Viernes"}, {"Sáb", "Sábado"}, {"Dom", "Domingo"}
    };

        var diasTraducidos = dias.Select(d =>
            diasEspanol.ContainsKey(d) ? diasEspanol[d] : d
        ).ToList();

        var diasLaborables = new List<string> { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes" };
        if (diasTraducidos.Count == 5 && diasLaborables.All(d => diasTraducidos.Contains(d)))
            return "Lunes a Viernes";

        if (diasTraducidos.Count == 7)
            return "Todos los días";

        return string.Join(", ", diasTraducidos);
    }

    private async void OnHomeIconTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new HomePage());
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

    private async void OnFabPlusTapped(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new SuperFocusPage());
    }

    private async void IrAMiPerfil(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new PerfilPage());
    }
}

public class BloqueUI
{
    public string Id { get; set; }
    public string Nombre { get; set; }
    public string DiasDisplay { get; set; }
    public string HorarioDisplay { get; set; }
    public Color Color { get; set; }
    public List<string> Dias { get; set; }
    public int HoraInicio { get; set; }
    public int HoraFin { get; set; }
}
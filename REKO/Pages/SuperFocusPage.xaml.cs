using Microsoft.Maui.Controls.Shapes;
using REKO.Classes;

namespace REKO;

public partial class SuperFocusPage : ContentPage
{
    private CancellationTokenSource? _runCts;
    private DateTime _endUtc;
    private int _totalMinutes;
    private string _lastDisplay = "";

    private const string RunningKey = "SuperFocus_Running_v1";
    private const string EndKey = "SuperFocus_EndUtc_v1";
    private const string TotalMinKey = "SuperFocus_TotalMin_v1";

    private CancellationTokenSource? _gradCts;

    private Microsoft.Maui.Controls.Shapes.Path? _progressPath;
    private double _startAngleRadians = -Math.PI / 2;
    private double _totalRadians = 2 * Math.PI;
    private Point _center = new(100, 100);
    private double _radius = 95;

    public SuperFocusPage()
    {
        InitializeComponent();
        this.TranslationY = Application.Current?.MainPage?.Height ?? 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await this.TranslateTo(0, 0, 300, Easing.CubicOut);

        SetupScroll.IsVisible = true;
        RunningLayer.IsVisible = false;
        SetupPanel.Opacity = 1;
        SetupPanel.Scale = 1;

        if (Preferences.Default.Get(RunningKey, false))
        {
            _totalMinutes = Preferences.Default.Get(TotalMinKey, 25);
            long ticks = Preferences.Default.Get<long>(EndKey, 0);
            _endUtc = ticks > 0 ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;

            if (_endUtc > DateTime.UtcNow)
            {
                await HideSetupShowDigitsAsync(playGradient: true);
                StartTimer();
            }
            else
            {
                await CloseAsync();
            }
        }
    }

    private void StopGradientAnimation()
    {
        _gradCts?.Cancel();
        _gradCts = null;
        this.AbortAnimation("gradMorph");
    }

    private static Color Lerp(Color a, Color b, double t) =>
        Color.FromRgba(
            a.Red + (b.Red - a.Red) * t,
            a.Green + (b.Green - a.Green) * t,
            a.Blue + (b.Blue - a.Blue) * t,
            a.Alpha + (b.Alpha - a.Alpha) * t
        );

    private static Color RotateHue(Color color, double degrees)
    {
        color.ToHsv(out float h, out float s, out float v);
        h = (h + (float)degrees) % 360f;
        if (h < 0f) h += 360f;
        return Color.FromHsv(h, s, v);
    }

    private void OnChipTimeClicked(object sender, EventArgs e)
    {
        if (sender is Button b && int.TryParse((string)b.CommandParameter, out int m))
        {
            TxtMinutos.Text = m.ToString();
        }
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        if (!int.TryParse(TxtMinutos.Text?.Trim(), out int m) || m <= 0)
        {
            //await DisplayAlert("Tiempo inválido", "Introduce los minutos de enfoque.", "OK");
            return;
        }
        await StartWithMinutesAsync(m);
    }

    private async Task StartWithMinutesAsync(int minutes)
    {
        _totalMinutes = minutes;
        _endUtc = DateTime.UtcNow.AddMinutes(minutes);

        Preferences.Default.Set(RunningKey, true);
        Preferences.Default.Set(TotalMinKey, _totalMinutes);
        Preferences.Default.Set(EndKey, _endUtc.Ticks);

        await HideSetupShowDigitsAsync(playGradient: true);
        UpdateUi();
        StartTimer();

        DeviceDisplay.KeepScreenOn = true;
        await FocusAutoScheduler.EvaluateNowAsync();
    }

    private async Task HideSetupShowDigitsAsync(bool playGradient)
    {
        var t1 = SetupPanel.FadeTo(0, 160, Easing.CubicIn);
        var t2 = SetupPanel.ScaleTo(0.96, 160, Easing.CubicIn);
        await Task.WhenAll(t1, t2);

        SetupScroll.IsVisible = false;
        playGradient = true;
        ShowOnlyDigits();
    }

    private void ShowOnlyDigits()
    {
        RunningLayer.Opacity = 0;
        RunningLayer.IsVisible = true;
        _ = RunningLayer.FadeTo(1, 160, Easing.CubicOut);
        UpdateUi();
    }

    private async void OnCancelSetup(object sender, EventArgs e)
    {
        if (!Preferences.Default.Get(RunningKey, false))
            await CloseAsync();
    }

    private void StartTimer()
    {
        _runCts?.Cancel();
        var cts = new CancellationTokenSource();
        _runCts = cts;

        Device.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            if (cts.IsCancellationRequested) return false;

            var remaining = _endUtc - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                MainThread.BeginInvokeOnMainThread(async () => await FinishAsync(autoCompleted: true));
                return false;
            }

            MainThread.BeginInvokeOnMainThread(UpdateUi);
            return true;
        });
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopGradientAnimation();
    }

    private async Task PulseAsync(View v)
    {
        try
        {
            await v.ScaleTo(1.06, 90, Easing.CubicOut);
            await v.ScaleTo(1.00, 110, Easing.CubicIn);
        }
        catch { }
    }

    private void UpdateUi()
    {
        var remaining = _endUtc - DateTime.UtcNow;
        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;

        LblCountdown.Text = $"Descanso de {_totalMinutes} min";

        double progress = 1 - (remaining.TotalSeconds / (_totalMinutes * 60));
        if (progress > 1) progress = 1;
        if (progress < 0) progress = 0;

        if (_progressPath == null)
        {
            _progressPath = ProgressPath;
        }

        if (_progressPath != null)
        {
            double sweepAngle = _totalRadians * (1 - progress);

            double endX = _center.X + _radius * Math.Cos(_startAngleRadians + sweepAngle);
            double endY = _center.Y + _radius * Math.Sin(_startAngleRadians + sweepAngle);
            Point endPoint = new(endX, endY);

            var arcSegment = new ArcSegment
            {
                Point = endPoint,
                Size = new Size(2 * _radius, 2 * _radius),
                SweepDirection = SweepDirection.Clockwise,
                IsLargeArc = sweepAngle > Math.PI
            };

            var pathFigure = new PathFigure
            {
                StartPoint = new Point(_center.X + _radius * Math.Cos(_startAngleRadians), _center.Y + _radius * Math.Sin(_startAngleRadians)),
                Segments = new PathSegmentCollection { arcSegment }
            };

            var pathGeometry = new PathGeometry
            {
                Figures = new PathFigureCollection { pathFigure }
            };

            _progressPath.Data = pathGeometry;

            if (progress > 0)
            {
                _ = _progressPath.ScaleTo(1.05, 100, Easing.SinInOut).ContinueWith(t => _progressPath.ScaleTo(1.0, 100, Easing.SinInOut));
            }
        }
    }

    private async Task FinishAsync(bool autoCompleted)
    {
        _runCts?.Cancel();
        _runCts = null;

        Preferences.Default.Remove(RunningKey);
        Preferences.Default.Remove(EndKey);
        Preferences.Default.Remove(TotalMinKey);
        DeviceDisplay.KeepScreenOn = false;

        StopGradientAnimation();

        await CloseAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (Preferences.Default.Get(RunningKey, false))
            return true;
        return base.OnBackButtonPressed();
    }

    private async Task CloseAsync()
    {
        await this.TranslateTo(0, this.Height, 260, Easing.CubicIn);
        if (Navigation.ModalStack.LastOrDefault() == this)
            await Navigation.PopModalAsync(false);

        StopGradientAnimation();
    }

    private async void OnStopClicked(object sender, EventArgs e)
    {
        bool ok = await DisplayAlert("Finalizar", "¿Deseas salir del modo Super Focus?", "Sí", "No");
        if (ok) await FinishAsync(autoCompleted: false);
    }
}

file static class ColorHsvExtensions
{
    public static void ToHsv(this Color c, out float h, out float s, out float v)
    {
        float r = (float)c.Red, g = (float)c.Green, b = (float)c.Blue;
        float max = MathF.Max(r, MathF.Max(g, b));
        float min = MathF.Min(r, MathF.Min(g, b));
        v = max;

        float d = max - min;
        s = max == 0f ? 0f : d / max;

        if (d == 0f) { h = 0f; return; }

        if (max == r) h = (g - b) / d + (g < b ? 6f : 0f);
        else if (max == g) h = (b - r) / d + 2f;
        else h = (r - g) / d + 4f;

        h *= 60f;
    }
}

namespace REKO;

using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls;
using System.Timers;

public partial class DescansoOcularPage : ContentPage
{
    private Timer _timer;
    private int _totalSegundos = 300;
    private int _restante;
    private float _progreso;
    private bool _enEjecucion = false;

    public DescansoOcularPage()
    {
        InitializeComponent();
        _restante = _totalSegundos;
        DibujarGauge(0);
    }

    private void DibujarGauge(float progreso)
    {
        GaugeView.Drawable = new CircularDrawable(progreso);
        GaugeView.Invalidate();
        TimeSpan ts = TimeSpan.FromSeconds(_restante);
        LblTiempoRestante.Text = $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private void OnIniciarClicked(object sender, EventArgs e)
    {
        if (_enEjecucion)
            return;

        _enEjecucion = true;
        _timer = new Timer(1000);
        _timer.Elapsed += (s, ev) =>
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_restante > 0)
                {
                    _restante--;
                    _progreso = 1f - (_restante / (float)_totalSegundos);
                    DibujarGauge(_progreso);
                }
                else
                {
                    _timer.Stop();
                    _enEjecucion = false;
                    //DisplayAlert("¡Descanso finalizado! 👁", "Ya puedes volver a concentrarte.", "OK");
                }
            });
        };
        _timer.Start();
    }

    private void OnReiniciarClicked(object sender, EventArgs e)
    {
        _timer?.Stop();
        _enEjecucion = false;
        _restante = _totalSegundos;
        _progreso = 0;
        DibujarGauge(_progreso);
    }

    private async void OnVolverHomeClicked(object sender, EventArgs e)
    {
        await Navigation.PopToRootAsync();
    }

    private class CircularDrawable : IDrawable
    {
        private readonly float _progress;

        public CircularDrawable(float progress)
        {
            _progress = progress;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float stroke = 20;
            float radius = (float)(dirtyRect.Width / 2 - stroke);
            PointF center = new((float)dirtyRect.Width / 2, (float)dirtyRect.Height / 2);

            // Fondo gris
            canvas.StrokeColor = Colors.LightGray;
            canvas.StrokeSize = stroke;
            canvas.DrawCircle(center, radius);

            // Progreso violeta
            canvas.StrokeColor = Color.FromArgb("#7B61FF");
            canvas.StrokeSize = stroke;
            canvas.DrawArc(center.X - radius, center.Y - radius,
                           radius * 2, radius * 2,
                           270, 360 * _progress, false, false);
        }
    }
}
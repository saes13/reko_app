using Microsoft.Maui.Graphics;

namespace REKO.Classes;

public class ProgresoCircularDrawable : IDrawable
{
    public float Progreso { get; set; } = 0.6f; // Por defecto 60%

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float centerX = dirtyRect.Width / 2;
        float centerY = dirtyRect.Height / 2;
        float radius = Math.Min(dirtyRect.Width, dirtyRect.Height) / 2 - 5;

        // Círculo de fondo
        canvas.StrokeColor = Colors.White.WithAlpha(0.3f);
        canvas.StrokeSize = 6;
        canvas.DrawCircle(centerX, centerY, radius);

        // Arco de progreso
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 6;
        canvas.DrawArc(centerX - radius, centerY - radius,
                       radius * 2, radius * 2,
                       270, 360 * Progreso, true, false);

        // Texto
        canvas.FontSize = 14;
        canvas.FontColor = Colors.White;
        canvas.DrawString($"{(int)(Progreso * 5)}/5",
                          centerX - radius,
                          centerY - radius,
                          radius * 2,
                          radius * 2,
                          HorizontalAlignment.Center,
                          VerticalAlignment.Center,
                          TextFlow.OverflowBounds);
    }
}

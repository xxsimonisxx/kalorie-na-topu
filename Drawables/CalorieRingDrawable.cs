using Microsoft.Maui.Graphics;

namespace KalorieApp.Drawables;

// Draws the big progress ring on the dashboard: a track circle plus a progress
// arc starting at the top (12 o'clock) and sweeping clockwise.
public class CalorieRingDrawable : IDrawable
{
	public float Progress { get; set; }            // 0..1
	public Color Ring { get; set; } = Color.FromArgb("#F5B50A");
	public Color Track { get; set; } = Color.FromArgb("#2A2D34");
	public float Thickness { get; set; } = 20f;

	public void Draw(ICanvas canvas, RectF rect)
	{
		float cx = rect.Center.X;
		float cy = rect.Center.Y;
		float radius = Math.Min(rect.Width, rect.Height) / 2f - Thickness / 2f - 2f;
		if (radius <= 0) return;

		canvas.StrokeSize = Thickness;
		canvas.StrokeLineCap = LineCap.Round;

		// Track
		canvas.StrokeColor = Track;
		canvas.DrawCircle(cx, cy, radius);

		// Progress arc (top = 90°, clockwise)
		float p = Math.Clamp(Progress, 0f, 1f);
		if (p > 0f)
		{
			canvas.StrokeColor = Ring;
			float start = 90f;
			float end = 90f - 360f * p;
			canvas.DrawArc(cx - radius, cy - radius, radius * 2f, radius * 2f, start, end, true, false);
		}
	}
}

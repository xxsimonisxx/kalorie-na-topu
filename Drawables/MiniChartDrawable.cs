using Microsoft.Maui.Graphics;

namespace KalorieApp.Drawables;

// Small line/bar chart for the Progress tab. Draws to scale with a faint grid,
// an optional dashed goal line, and first/last axis labels. Theme colours are set
// via properties (defaults suit the app's dark theme).
public class MiniChartDrawable : IDrawable
{
	public List<double> Values { get; set; } = new();
	public List<string> Labels { get; set; } = new();
	public double? GoalLine { get; set; }
	public bool Bars { get; set; }

	public Color Accent { get; set; } = Color.FromArgb("#F5B50A");
	public Color TextColor { get; set; } = Color.FromArgb("#9A9DA6");
	public Color Grid { get; set; } = Color.FromArgb("#2A2D34");

	public void Draw(ICanvas canvas, RectF rect)
	{
		const float padL = 6, padR = 6, padT = 10, padB = 20;
		var plot = new RectF(rect.X + padL, rect.Y + padT,
							 rect.Width - padL - padR, rect.Height - padT - padB);

		canvas.FontSize = 11;

		if (Values.Count == 0)
		{
			canvas.FontColor = TextColor;
			canvas.DrawString("Zatím žádná data", rect, HorizontalAlignment.Center, VerticalAlignment.Center);
			return;
		}

		double min = Values.Min();
		double max = Values.Max();
		if (GoalLine is double g)
		{
			min = Math.Min(min, g);
			max = Math.Max(max, g);
		}
		if (Math.Abs(max - min) < 1e-6)
		{
			max += 1;
			min -= 1;
		}
		// small headroom
		double pad = (max - min) * 0.1;
		min -= pad;
		max += pad;

		float Y(double v) => plot.Bottom - (float)((v - min) / (max - min)) * plot.Height;

		// grid: 3 horizontal lines
		canvas.StrokeColor = Grid;
		canvas.StrokeSize = 1;
		for (int i = 0; i <= 3; i++)
		{
			float y = plot.Top + plot.Height * i / 3f;
			canvas.DrawLine(plot.Left, y, plot.Right, y);
		}

		int n = Values.Count;

		if (Bars)
		{
			float slot = plot.Width / n;
			float bw = slot * 0.6f;
			canvas.FillColor = Accent;
			for (int i = 0; i < n; i++)
			{
				float cx = plot.Left + slot * i + slot / 2f;
				float top = Y(Values[i]);
				canvas.FillRoundedRectangle(cx - bw / 2f, top, bw, plot.Bottom - top, 3);
			}
		}
		else
		{
			// area + line
			var path = new PathF();
			for (int i = 0; i < n; i++)
			{
				float x = n == 1 ? plot.Center.X : plot.Left + plot.Width * i / (n - 1);
				float y = Y(Values[i]);
				if (i == 0) path.MoveTo(x, y);
				else path.LineTo(x, y);
			}
			canvas.StrokeColor = Accent;
			canvas.StrokeSize = 2.5f;
			canvas.DrawPath(path);

			canvas.FillColor = Accent;
			for (int i = 0; i < n; i++)
			{
				float x = n == 1 ? plot.Center.X : plot.Left + plot.Width * i / (n - 1);
				canvas.FillCircle(x, Y(Values[i]), 3f);
			}
		}

		// goal line (dashed)
		if (GoalLine is double goal)
		{
			float gy = Y(goal);
			canvas.StrokeColor = TextColor;
			canvas.StrokeSize = 1;
			canvas.StrokeDashPattern = new float[] { 4, 3 };
			canvas.DrawLine(plot.Left, gy, plot.Right, gy);
			canvas.StrokeDashPattern = null;
			canvas.FontColor = TextColor;
			canvas.DrawString($"cíl {goal:0}", plot.Right, gy - 12, HorizontalAlignment.Right);
		}

		// x labels: first and last
		if (Labels.Count > 0)
		{
			canvas.FontColor = TextColor;
			canvas.DrawString(Labels[0], plot.Left, plot.Bottom + 4, HorizontalAlignment.Left);
			if (Labels.Count > 1)
				canvas.DrawString(Labels[^1], plot.Right, plot.Bottom + 4, HorizontalAlignment.Right);
		}
	}
}

using Microsoft.Maui.Graphics;

namespace ADMonitor.Controls;

public sealed class LineChartDrawable : IDrawable
{
    public IReadOnlyList<ChartSeries> Series { get; init; } = [];
    public float MinY { get; init; } = 40;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.Antialias = true;

        var padding = 6f;
        var chart = new RectF(
            dirtyRect.X + padding,
            dirtyRect.Y + padding,
            Math.Max(0, dirtyRect.Width - padding * 2),
            Math.Max(0, dirtyRect.Height - padding * 2));

        if (chart.Width <= 0 || chart.Height <= 0 || Series.Count == 0)
        {
            canvas.RestoreState();
            return;
        }

        var values = Series.SelectMany(s => s.Values).ToList();
        if (values.Count == 0)
        {
            canvas.RestoreState();
            return;
        }

        var min = Math.Min(MinY, (float)values.Min());
        var max = (float)values.Max();
        if (max <= min)
            max = min + 1;

        foreach (var series in Series)
        {
            if (series.Values.Count == 0)
                continue;

            var path = new PathF();
            for (var i = 0; i < series.Values.Count; i++)
            {
                var (x, y) = GetPoint(chart, series.Values, i, min, max);
                if (i == 0)
                    path.MoveTo(x, y);
                else
                    path.LineTo(x, y);
            }

            canvas.StrokeColor = series.Color;
            canvas.StrokeSize = 2;
            canvas.DrawPath(path);

            canvas.FillColor = series.Color;
            for (var i = 0; i < series.Values.Count; i++)
            {
                var (x, y) = GetPoint(chart, series.Values, i, min, max);
                canvas.FillCircle(x, y, 3);
            }
        }

        canvas.RestoreState();
    }

    private static (float X, float Y) GetPoint(RectF chart, IReadOnlyList<int> values, int index, float min, float max)
    {
        var x = values.Count == 1
            ? chart.Left + chart.Width / 2
            : chart.Left + chart.Width * index / (values.Count - 1);

        var y = chart.Bottom - (values[index] - min) / (max - min) * chart.Height;
        return (x, y);
    }
}

public sealed record ChartSeries(IReadOnlyList<int> Values, Color Color, string Name);

using ScottPlot.Avalonia;
using ScottPlot.Plottables;
using System;

namespace Project;

public class Diagrams
{
    private readonly AvaPlot _chartControl;
    private readonly DataLogger _logger;

    public Diagrams(AvaPlot chartControl)
    {
        _chartControl = chartControl ?? throw new ArgumentNullException(nameof(chartControl));

        try
        {
            _chartControl.Plot.XLabel("сек");
            _chartControl.Plot.YLabel("Кбит/с");
            _chartControl.Plot.Axes.Margins(bottom: 0, left: 0);
            _chartControl.Plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#D5EAF9");

            _logger = _chartControl.Plot.Add.DataLogger();
            _logger.Color = ScottPlot.Color.FromHex("#3182CE");
            _logger.LineWidth = 2.5f;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка настройки графика: {ex.Message}");
        }
    }

    public void AddPoint(double timeInSeconds, double speedKbps)
    {
        if (_logger == null) return;
        _logger.Add(timeInSeconds, speedKbps);
        _chartControl.Refresh();
    }

    public void Clear()
    {
        if (_logger == null) return;
        _logger.Clear();
        _chartControl.Refresh();
    }
}
using Microsoft.Maui.Graphics;

namespace SplineFourierApp.Charts;

public enum SeriesStyle { Line, DashedLine, Points }

/// <summary>Одна крива (або набір точок) на графіку.</summary>
public sealed class PlotSeries
{
    public required string Name { get; init; }
    public required double[] X { get; init; }
    public required double[] Y { get; init; }
    public required Color Color { get; init; }
    public SeriesStyle Style { get; init; } = SeriesStyle.Line;
    public float Width { get; init; } = 2.5f;

    /// <summary>Чи впливає серія на масштаб осей (поліном Лагранжа "вилітає" за межі — його лише обрізаємо).</summary>
    public bool AffectsRange { get; init; } = true;
}

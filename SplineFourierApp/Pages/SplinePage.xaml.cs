using System.Globalization;
using System.Text;
using SplineFourier.Core;
using SplineFourierApp.Charts;
using SplineFourierApp.Helpers;

namespace SplineFourierApp.Pages;

public partial class SplinePage : ContentPage
{
    private readonly PlotDrawable _plot = new();
    private bool _ready;
    private bool? _wide;

    public SplinePage()
    {
        InitializeComponent();
        Chart.Drawable = _plot;

        FunctionPicker.ItemsSource = TestFunctions.Interpolation
            .Select(f => $"{f.Name}:  {f.Formula}").ToList();
        FunctionPicker.SelectedIndex = 0;

        _ready = true;
        ApplyDefaults();
        Build();
    }

    private InterpolationFunction CurrentFunction =>
        TestFunctions.Interpolation[Math.Max(0, FunctionPicker.SelectedIndex)];

    // ---------- Адаптивність: вузький (iPhone) / широкий (Windows, iPad) макет ----------
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0) return;
        bool wide = width >= AdaptiveLayout.WideBreakpoint;
        if (_wide == wide) return;
        _wide = wide;
        AdaptiveLayout.Apply(Root, ControlsCard, ChartCard, Chart, wide);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (Application.Current is { } app) app.RequestedThemeChanged += OnThemeChanged;
        Chart.Invalidate();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (Application.Current is { } app) app.RequestedThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Chart.Invalidate();

    // ---------- Події ----------
    private void OnFunctionChanged(object? sender, EventArgs e)
    {
        if (!_ready) return;
        ApplyDefaults();
        Build();
    }

    private void OnBuildClicked(object? sender, EventArgs e) => Build();
    private void OnEntryCompleted(object? sender, EventArgs e) => Build();

    private void OnResetClicked(object? sender, EventArgs e)
    {
        ApplyDefaults();
        Build();
    }

    private void ApplyDefaults()
    {
        var fn = CurrentFunction;
        AEntry.Text = fn.DefaultA;
        BEntry.Text = fn.DefaultB;
        NodesEntry.Text = fn.DefaultNodes.ToString(CultureInfo.InvariantCulture);
        GridEntry.Text = "400";
    }

    // ---------- Основна дія: аналог button1_Click із прикладу викладача ----------
    private void Build()
    {
        if (!InputParser.TryDouble(AEntry.Text, out double a) || !InputParser.TryDouble(BEntry.Text, out double b))
        { ShowError("Поля a та b мають містити числа."); return; }
        if (!InputParser.TryInt(NodesEntry.Text, out int ne) || !InputParser.TryInt(GridEntry.Text, out int ngr))
        { ShowError("Кількість вузлів і точок графіка — цілі числа."); return; }
        if (a >= b) { ShowError("Має виконуватись a < b."); return; }
        if (ne < 2 || ne > 200) { ShowError("Кількість вузлів Ne: від 2 до 200."); return; }
        if (ngr < 10 || ngr > 5000) { ShowError("Кількість точок графіка Ngr: від 10 до 5000."); return; }

        ErrorLabel.IsVisible = false;
        var fn = CurrentFunction;

        // 1. Вузли інтерполювання (xe, ye) — рівновіддалені
        double[] xe = Sampling.Linspace(a, b, ne);
        double[] ye = xe.Select(fn.F).ToArray();

        // 2. Коефіцієнти сплайна (CubSpln + Progonka всередині конструктора)
        var spline = new CubicSpline(xe, ye);

        // 3. Табулювання сплайна для графіка (XG, YG) та точної функції
        double[] xg = Sampling.Linspace(a, b, ngr + 1);
        double[] yg = xg.Select(spline.Evaluate).ToArray();
        double[] yf = xg.Select(fn.F).ToArray();

        var series = new List<PlotSeries>
        {
            new() { Name = "f(x)", X = xg, Y = yf, Color = Color.FromArgb("#94A3B8"), Style = SeriesStyle.DashedLine, Width = 2f },
            new() { Name = "Сплайн S(x)", X = xg, Y = yg, Color = Color.FromArgb("#6366F1"), Width = 3f },
            new() { Name = "Вузли", X = xe, Y = ye, Color = Color.FromArgb("#14B8A6"), Style = SeriesStyle.Points },
        };

        // 4. Похибка на густій сітці
        double[] dense = Sampling.Linspace(a, b, 2001);
        double splineErr = dense.Max(t => Math.Abs(fn.F(t) - spline.Evaluate(t)));
        var info = new StringBuilder($"Максимальна похибка сплайна: {Sci(splineErr)}");

        if (LagrangeSwitch.IsToggled)
        {
            double[] yl = xg.Select(t => LagrangePolynomial.Evaluate(xe, ye, t)).ToArray();
            series.Add(new()
            {
                Name = "Поліном Лагранжа", X = xg, Y = yl, Color = Color.FromArgb("#F97316"),
                Width = 2f, AffectsRange = false,
            });
            double lagErr = dense.Max(t => Math.Abs(fn.F(t) - LagrangePolynomial.Evaluate(xe, ye, t)));
            info.Append($"\nМаксимальна похибка полінома Лагранжа: {Sci(lagErr)}");
        }

        _plot.Series = series;
        ChartTitle.Text = $"f(x) = {fn.Formula},  вузлів: {ne}";
        ResultLabel.Text = info.ToString();
        CoefLabel.Text = BuildCoefficientTable(spline);
        Chart.Invalidate();
    }

    private static string BuildCoefficientTable(CubicSpline s)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture,
            $"{"i",3} {"x[i]",10} {"a[i]",10} {"b[i]",10} {"c[i]",10} {"d[i]",10}"));
        int rows = Math.Min(s.IntervalCount, 30);
        for (int i = 1; i <= rows; i++)
        {
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture,
                $"{i,3} {s.X[i],10:F4} {s.A[i],10:F4} {s.B[i],10:F4} {s.C[i],10:F4} {s.D[i],10:F4}"));
        }
        if (s.IntervalCount > rows) sb.AppendLine($"... ще {s.IntervalCount - rows} рядків");
        return sb.ToString().TrimEnd();
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private static string Sci(double v) => v.ToString("0.00e+0", CultureInfo.InvariantCulture);
}

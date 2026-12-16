using System.Globalization;
using System.Text;
using SplineFourier.Core;
using SplineFourierApp.Charts;
using SplineFourierApp.Helpers;

namespace SplineFourierApp.Pages;

public partial class FourierPage : ContentPage
{
    private const int MaxHarmonics = 50;

    private readonly PlotDrawable _plot = new();
    private FourierSeries? _series;
    private Func<double, double>? _f;
    private double[] _xs = Array.Empty<double>();
    private double[] _fy = Array.Empty<double>();
    private IDispatcherTimer? _timer;
    private bool _ready;
    private bool? _wide;

    public FourierPage()
    {
        InitializeComponent();
        Chart.Drawable = _plot;

        FunctionPicker.ItemsSource = TestFunctions.Periodic
            .Select(f => $"{f.Name}:  {f.Formula}").ToList();
        FunctionPicker.SelectedIndex = 0;
        LEntry.Text = "π";
        PointsEntry.Text = "2000";
        HarmonicsSlider.Value = 5;

        _ready = true;
        Rebuild();
    }

    private PeriodicFunction CurrentFunction =>
        TestFunctions.Periodic[Math.Max(0, FunctionPicker.SelectedIndex)];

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
        StopAnimation();
        if (Application.Current is { } app) app.RequestedThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Chart.Invalidate();

    // ---------- Події ----------
    private void OnFunctionChanged(object? sender, EventArgs e)
    {
        if (_ready) Rebuild();
    }

    private void OnBuildClicked(object? sender, EventArgs e) => Rebuild();
    private void OnLCompleted(object? sender, EventArgs e) => Rebuild();

    private void OnHarmonicsChanged(object? sender, ValueChangedEventArgs e)
    {
        if (!_ready) return;
        int n = (int)Math.Round(e.NewValue);
        if (Math.Abs(e.NewValue - n) > 1e-6)      // "прилипання" повзунка до цілих значень
        {
            HarmonicsSlider.Value = n;
            return;
        }
        Redraw();
    }

    private void OnAnimateClicked(object? sender, EventArgs e)
    {
        if (_timer is { IsRunning: true }) { StopAnimation(); return; }

        _timer ??= Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(160);
        _timer.Tick -= OnTimerTick;
        _timer.Tick += OnTimerTick;

        HarmonicsSlider.Value = 1;
        AnimateButton.Text = "■ Стоп";
        _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (HarmonicsSlider.Value >= HarmonicsSlider.Maximum) { StopAnimation(); return; }
        HarmonicsSlider.Value += 1;
    }

    private void StopAnimation()
    {
        _timer?.Stop();
        AnimateButton.Text = "▶ Анімація";
    }

    // ---------- Перерахунок коефіцієнтів (змінилась функція або L) ----------
    private void Rebuild()
    {
        if (!InputParser.TryDouble(LEntry.Text, out double l) || l <= 0 || l > 1000)
        {
            ErrorLabel.Text = "Півперіод L має бути додатним числом (наприклад 3.14 або π).";
            ErrorLabel.IsVisible = true;
            return;
        }
        // Ne > 2·NG, щоб гармоніки до 50-ї не накладалися (аліасинг) на дискретній сітці
        if (!InputParser.TryInt(PointsEntry.Text, out int ne) || ne < 2 * MaxHarmonics + 1 || ne > 100000)
        {
            ErrorLabel.Text = $"Кількість точок Ne — ціле число від {2 * MaxHarmonics + 1} до 100000.";
            ErrorLabel.IsVisible = true;
            return;
        }
        ErrorLabel.IsVisible = false;

        var fn = CurrentFunction;
        _f = x => fn.F(x, l);
        _series = new FourierSeries(_f, l, MaxHarmonics, ne);
        _xs = Sampling.Linspace(-l, l, 801);
        _fy = _xs.Select(_f).ToArray();

        ChartTitle.Text = $"f(x) = {fn.Formula},  x ∈ [−L; L]";
        NoteLabel.Text = fn.Note;
        Redraw();
    }

    // ---------- Перемальовування (змінилось лише N) ----------
    private void Redraw()
    {
        if (_series is null || _f is null) return;

        int n = (int)Math.Round(HarmonicsSlider.Value);
        double[] sum = _xs.Select(x => _series.Evaluate(x, n)).ToArray();

        _plot.Series = new List<PlotSeries>
        {
            new() { Name = "f(x)", X = _xs, Y = _fy, Color = Color.FromArgb("#94A3B8"), Style = SeriesStyle.DashedLine, Width = 2f },
            new() { Name = $"Сума ряду, N = {n}", X = _xs, Y = sum, Color = Color.FromArgb("#6366F1"), Width = 3f },
        };

        HarmonicsLabel.Text = $"Кількість гармонік N = {n}";
        double rms = _series.Rms(_f, n);
        ResultLabel.Text = $"Середньоквадратична похибка: {rms.ToString("0.000e+0", CultureInfo.InvariantCulture)}";
        CoefLabel.Text = BuildCoefficientTable(_series, n);
        Chart.Invalidate();
    }

    private static string BuildCoefficientTable(FourierSeries s, int n)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine(string.Create(inv, $"a0/2 = {s.A0 / 2:F5}"));
        sb.AppendLine(string.Create(inv, $"{"k",3} {"ak",11} {"bk",11} {"ck",11}"));
        int rows = Math.Min(n, 15);
        for (int k = 1; k <= rows; k++)
            sb.AppendLine(string.Create(inv, $"{k,3} {s.An[k],11:F5} {s.Bn[k],11:F5} {s.Cn[k],11:F5}"));
        if (n > rows) sb.AppendLine($"... ще {n - rows} гармонік");
        return sb.ToString().TrimEnd();
    }
}

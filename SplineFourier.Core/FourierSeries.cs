namespace SplineFourier.Core;

/// <summary>
/// Тригонометричний ряд Фур'є функції f з періодом TP = 2L на проміжку [−L, L].
/// Кругова частота w = 2π/TP = π/L.
/// Часткова сума: a0/2 + Σ_{k=1..N} ( a_k·cos(k·w·x) + b_k·sin(k·w·x) ).
/// Коефіцієнти обчислюються формулою правих прямокутників на Ne рівних підінтервалах:
/// h = TP/Ne,  x_i = −L + i·h,  i = 1..Ne,
/// a0 = (2/Ne)·Σ f(x_i),  a_k = (2/Ne)·Σ f(x_i)·cos(k·w·x_i),  b_k = (2/Ne)·Σ f(x_i)·sin(k·w·x_i).
/// </summary>
public sealed class FourierSeries
{
    public double HalfPeriod { get; }
    public int MaxHarmonics { get; }

    /// <summary>Ne — кількість підінтервалів дискретизації періоду.</summary>
    public int Points { get; }

    /// <summary>Коефіцієнт a0 (у сумі він входить як a0/2).</summary>
    public double A0 { get; }

    /// <summary>An[k] — коефіцієнт при cos(k·w·x), k = 1..MaxHarmonics (An[0] не використовується).</summary>
    public double[] An { get; }

    /// <summary>Bn[k] — коефіцієнт при sin(k·w·x), k = 1..MaxHarmonics (Bn[0] не використовується).</summary>
    public double[] Bn { get; }

    /// <summary>Cn[k] = √(a_k² + b_k²) — амплітудний спектр, k = 1..MaxHarmonics.</summary>
    public double[] Cn { get; }

    public FourierSeries(Func<double, double> f, double halfPeriod, int maxHarmonics, int points = 2000)
    {
        ArgumentNullException.ThrowIfNull(f);
        if (!(halfPeriod > 0)) throw new ArgumentOutOfRangeException(nameof(halfPeriod));
        if (maxHarmonics < 1) throw new ArgumentOutOfRangeException(nameof(maxHarmonics));
        if (points < 2) throw new ArgumentOutOfRangeException(nameof(points));

        HalfPeriod = halfPeriod;
        MaxHarmonics = maxHarmonics;
        Points = points;
        An = new double[maxHarmonics + 1];
        Bn = new double[maxHarmonics + 1];
        Cn = new double[maxHarmonics + 1];

        double al = -halfPeriod;
        double tp = 2 * halfPeriod;          // період TP
        double w = 2 * Math.PI / tp;         // кругова частота
        double h = tp / points;              // крок дискретизації

        // Значення функції у правих кінцях підінтервалів: x_i = −L + i·h, i = 1..Ne
        var xe = new double[points + 1];
        var ye = new double[points + 1];
        for (int i = 1; i <= points; i++)
        {
            xe[i] = al + i * h;
            ye[i] = f(xe[i]);
        }

        // a0
        double s0 = 0;
        for (int i = 1; i <= points; i++) s0 += ye[i];
        A0 = 2.0 / points * s0;

        // a_k, b_k; добуток k·w рахується один раз для кожної гармоніки
        for (int k = 1; k <= maxHarmonics; k++)
        {
            double kom = k * w;
            double sa = 0, sb = 0;
            for (int i = 1; i <= points; i++)
            {
                double arg = kom * xe[i];
                sa += ye[i] * Math.Cos(arg);
                sb += ye[i] * Math.Sin(arg);
            }
            An[k] = 2.0 / points * sa;
            Bn[k] = 2.0 / points * sb;
            Cn[k] = Math.Sqrt(An[k] * An[k] + Bn[k] * Bn[k]);
        }
    }

    /// <summary>Часткова сума ряду з першими <paramref name="harmonics"/> гармоніками.</summary>
    public double Evaluate(double x, int harmonics)
    {
        harmonics = Math.Clamp(harmonics, 0, MaxHarmonics);
        double sum = A0 / 2;
        double d = Math.PI / HalfPeriod * x;  // w·x
        for (int k = 1; k <= harmonics; k++)
            sum += An[k] * Math.Cos(k * d) + Bn[k] * Math.Sin(k * d);
        return sum;
    }

    /// <summary>
    /// Середньоквадратична похибка наближення функції f частковою сумою,
    /// оцінена на <paramref name="samples"/> серединах рівних частин [−L, L].
    /// </summary>
    public double Rms(Func<double, double> f, int harmonics, int samples = 2000)
    {
        double h = 2 * HalfPeriod / samples;
        double acc = 0;
        for (int i = 0; i < samples; i++)
        {
            double x = -HalfPeriod + (i + 0.5) * h;
            double d = f(x) - Evaluate(x, harmonics);
            acc += d * d;
        }
        return Math.Sqrt(acc / samples);
    }
}

namespace SplineFourier.Core;

/// <summary>
/// Тригонометричний ряд Фур'є функції f на проміжку [−L, L] (L — півперіод):
/// S_N(x) = a0/2 + Σ_{n=1..N} ( a_n·cos(nπx/L) + b_n·sin(nπx/L) ),
/// a_n = (1/L)∫ f(x)·cos(nπx/L) dx,  b_n = (1/L)∫ f(x)·sin(nπx/L) dx.
/// Інтеграли обчислюються складеною формулою Сімпсона.
/// </summary>
public sealed class FourierSeries
{
    public double HalfPeriod { get; }
    public int MaxHarmonics { get; }

    /// <summary>Коефіцієнт a0 (у сумі він входить як a0/2).</summary>
    public double A0 { get; }

    /// <summary>An[n] — коефіцієнт при cos(nπx/L), n = 1..MaxHarmonics (An[0] не використовується).</summary>
    public double[] An { get; }

    /// <summary>Bn[n] — коефіцієнт при sin(nπx/L), n = 1..MaxHarmonics (Bn[0] не використовується).</summary>
    public double[] Bn { get; }

    public FourierSeries(Func<double, double> f, double halfPeriod, int maxHarmonics, int intervals = 4000)
    {
        ArgumentNullException.ThrowIfNull(f);
        if (!(halfPeriod > 0)) throw new ArgumentOutOfRangeException(nameof(halfPeriod));
        if (maxHarmonics < 1) throw new ArgumentOutOfRangeException(nameof(maxHarmonics));
        if (intervals % 2 != 0) intervals++;          // для Сімпсона потрібна парна кількість

        HalfPeriod = halfPeriod;
        MaxHarmonics = maxHarmonics;
        An = new double[maxHarmonics + 1];
        Bn = new double[maxHarmonics + 1];

        double h = 2 * halfPeriod / intervals;
        var x = new double[intervals + 1];
        var wy = new double[intervals + 1];           // вага Сімпсона × f(x)
        for (int i = 0; i <= intervals; i++)
        {
            x[i] = -halfPeriod + i * h;
            double w = (i == 0 || i == intervals) ? 1 : (i % 2 == 1 ? 4 : 2);
            wy[i] = w * f(x[i]);
        }

        double k = h / 3 / halfPeriod;

        double s0 = 0;
        for (int i = 0; i <= intervals; i++) s0 += wy[i];
        A0 = s0 * k;

        for (int n = 1; n <= maxHarmonics; n++)
        {
            double omega = n * Math.PI / halfPeriod;
            double sa = 0, sb = 0;
            for (int i = 0; i <= intervals; i++)
            {
                double arg = omega * x[i];
                sa += wy[i] * Math.Cos(arg);
                sb += wy[i] * Math.Sin(arg);
            }
            An[n] = sa * k;
            Bn[n] = sb * k;
        }
    }

    /// <summary>Часткова сума ряду з першими <paramref name="harmonics"/> гармоніками.</summary>
    public double Evaluate(double x, int harmonics)
    {
        harmonics = Math.Clamp(harmonics, 0, MaxHarmonics);
        double sum = A0 / 2;
        double w = Math.PI * x / HalfPeriod;
        for (int n = 1; n <= harmonics; n++)
            sum += An[n] * Math.Cos(n * w) + Bn[n] * Math.Sin(n * w);
        return sum;
    }

    /// <summary>Середньоквадратична похибка наближення функції f частковою сумою.</summary>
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

using SplineFourier.Core;
using Xunit;

namespace SplineFourier.Tests;

public class MathTests
{
    [Fact]
    public void Progonka_SolvesKnownSystem()
    {
        // Матриця tridiag(-1, 2, -1), точний розв'язок x = 1..5
        int n = 5;
        var lower = new double[n]; var diag = new double[n]; var upper = new double[n];
        var xTrue = new double[] { 1, 2, 3, 4, 5 };
        var rhs = new double[n];
        for (int i = 0; i < n; i++)
        {
            diag[i] = 2; lower[i] = i > 0 ? -1 : 0; upper[i] = i < n - 1 ? -1 : 0;
            rhs[i] = diag[i] * xTrue[i]
                   + (i > 0 ? lower[i] * xTrue[i - 1] : 0)
                   + (i < n - 1 ? upper[i] * xTrue[i + 1] : 0);
        }
        var x = TridiagonalSolver.Progonka(lower, diag, upper, rhs);
        for (int i = 0; i < n; i++) Assert.Equal(xTrue[i], x[i], 10);
    }

    [Fact]
    public void Spline_PassesThroughNodes()
    {
        var x = Sampling.Linspace(-1, 1, 11);
        var y = x.Select(t => 1 / (1 + 25 * t * t)).ToArray();
        var s = new CubicSpline(x, y);
        for (int i = 0; i < x.Length; i++) Assert.Equal(y[i], s.Evaluate(x[i]), 10);
    }

    [Fact]
    public void Spline_IsNatural_AndFirstDerivativeIsContinuous()
    {
        var x = Sampling.Linspace(0, 6, 9);
        var y = x.Select(Math.Sin).ToArray();
        var s = new CubicSpline(x, y);
        Assert.Equal(0, s.C[0]);
        Assert.Equal(0, s.C[s.IntervalCount]);
        for (int i = 1; i < s.IntervalCount; i++)
        {
            double left = s.B[i];
            double right = s.B[i + 1] - s.C[i + 1] * s.H[i + 1] + s.D[i + 1] * s.H[i + 1] * s.H[i + 1] / 2;
            Assert.Equal(left, right, 9);
        }
    }

    [Fact]
    public void Spline_ReproducesLinearData()
    {
        var x = new double[] { 0, 1, 2.5, 4 };
        var y = x.Select(t => 3 * t - 2).ToArray();
        var s = new CubicSpline(x, y);
        foreach (double t in new[] { 0.3, 1.7, 3.9 }) Assert.Equal(3 * t - 2, s.Evaluate(t), 10);
    }

    [Fact]
    public void Spline_ApproximatesSine()
    {
        var x = Sampling.Linspace(0, 2 * Math.PI, 21);
        var s = new CubicSpline(x, x.Select(Math.Sin).ToArray());
        double maxErr = Sampling.Linspace(0, 2 * Math.PI, 1000).Max(t => Math.Abs(Math.Sin(t) - s.Evaluate(t)));
        Assert.True(maxErr < 1e-3, $"max error = {maxErr}");
    }

    [Fact]
    public void Fourier_UsesRightRectangles()
    {
        // Ne = 8 підінтервалів на [−L, L]: x_i = −L + i·h, i = 1..Ne, h = 2L/Ne, w = π/L
        Func<double, double> f = x => Math.Exp(0.3 * x) + x;
        double l = 2.0; int ne = 8, ng = 3;
        var fs = new FourierSeries(f, l, ng, ne);
        double h = 2 * l / ne, w = Math.PI / l;
        double a0 = 0;
        for (int i = 1; i <= ne; i++) a0 += f(-l + i * h);
        Assert.Equal(2.0 / ne * a0, fs.A0, 12);
        for (int k = 1; k <= ng; k++)
        {
            double ak = 0, bk = 0;
            for (int i = 1; i <= ne; i++)
            {
                double x = -l + i * h;
                ak += f(x) * Math.Cos(k * w * x);
                bk += f(x) * Math.Sin(k * w * x);
            }
            Assert.Equal(2.0 / ne * ak, fs.An[k], 12);
            Assert.Equal(2.0 / ne * bk, fs.Bn[k], 12);
            Assert.Equal(Math.Sqrt(fs.An[k] * fs.An[k] + fs.Bn[k] * fs.Bn[k]), fs.Cn[k], 12);
        }
    }

    [Fact]
    public void Fourier_SquareWave_HasKnownCoefficients()
    {
        var fs = new FourierSeries(x => x < 0 ? -1 : (x > 0 ? 1 : 0), Math.PI, 7);
        // Точне значення a0 = a1 = 0; праві прямокутники беруть f(L) = 1 у правому кінці,
        // тому через стрибок на краю періоду з'являється зсув 2/Ne (зменшується зі зростанням Ne).
        Assert.Equal(2.0 / fs.Points, fs.A0, 9);
        Assert.Equal(-2.0 / fs.Points, fs.An[1], 9);
        Assert.Equal(4 / Math.PI, fs.Bn[1], 4);
        Assert.Equal(0, fs.Bn[2], 6);
        Assert.Equal(4 / (3 * Math.PI), fs.Bn[3], 4);
    }

    [Fact]
    public void Fourier_Parabola_HasKnownCoefficients()
    {
        var fs = new FourierSeries(x => x * x, Math.PI, 5);
        Assert.Equal(2 * Math.PI * Math.PI / 3, fs.A0, 4);
        Assert.Equal(-4.0, fs.An[1], 4);          // 4(−1)^k / k²
        Assert.Equal(1.0, fs.An[2], 4);
        Assert.Equal(0, fs.Bn[1], 4);
    }

    [Fact]
    public void Fourier_RectangularPulse_HasAmplitudeSpectrum()
    {
        // f = 1 при −π/2 < x ≤ π/2, інакше 0; точні амплітуди: c1 = 2/π, c3 = 2/(3π), c5 = 2/(5π), парні — 0
        var fs = new FourierSeries(x => x > -Math.PI / 2 && x <= Math.PI / 2 ? 1 : 0, Math.PI, 6);
        Assert.Equal(1.0, fs.A0, 3);
        Assert.Equal(2 / Math.PI, fs.Cn[1], 3);
        Assert.Equal(0, fs.Cn[2], 3);
        Assert.Equal(2 / (3 * Math.PI), fs.Cn[3], 3);
        Assert.Equal(0, fs.Cn[4], 3);
        Assert.Equal(2 / (5 * Math.PI), fs.Cn[5], 3);
    }

    [Fact]
    public void Fourier_PartialSumConverges()
    {
        Func<double, double> f = x => Math.Abs(x);
        var fs = new FourierSeries(f, Math.PI, 40);
        Assert.True(fs.Rms(f, 40) < fs.Rms(f, 3));
    }
}

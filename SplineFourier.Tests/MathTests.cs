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
    public void Fourier_SquareWave_HasKnownCoefficients()
    {
        var fs = new FourierSeries(x => x < 0 ? -1 : (x > 0 ? 1 : 0), Math.PI, 7);
        Assert.Equal(0, fs.A0, 6);
        Assert.Equal(4 / Math.PI, fs.Bn[1], 4);
        Assert.Equal(0, fs.Bn[2], 6);
        Assert.Equal(4 / (3 * Math.PI), fs.Bn[3], 4);
        Assert.Equal(0, fs.An[1], 6);
    }

    [Fact]
    public void Fourier_Parabola_HasKnownCoefficients()
    {
        var fs = new FourierSeries(x => x * x, Math.PI, 5);
        Assert.Equal(2 * Math.PI * Math.PI / 3, fs.A0, 5);
        Assert.Equal(-4.0, fs.An[1], 5);          // 4(−1)^n / n²
        Assert.Equal(1.0, fs.An[2], 5);
        Assert.Equal(0, fs.Bn[1], 6);
    }

    [Fact]
    public void Fourier_PartialSumConverges()
    {
        Func<double, double> f = x => Math.Abs(x);
        var fs = new FourierSeries(f, Math.PI, 40);
        Assert.True(fs.Rms(f, 40) < fs.Rms(f, 3));
    }
}

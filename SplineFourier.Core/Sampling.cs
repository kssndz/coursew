namespace SplineFourier.Core;

public static class Sampling
{
    /// <summary>count рівновіддалених точок від a до b включно (count ≥ 2).</summary>
    public static double[] Linspace(double a, double b, int count)
    {
        if (count < 2) throw new ArgumentOutOfRangeException(nameof(count));
        var r = new double[count];
        double h = (b - a) / (count - 1);
        for (int i = 0; i < count; i++) r[i] = a + i * h;
        r[count - 1] = b;
        return r;
    }
}

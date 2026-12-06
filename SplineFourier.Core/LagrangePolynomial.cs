namespace SplineFourier.Core;

/// <summary>
/// Інтерполяційний многочлен Лагранжа. Потрібен, щоб показати, чому на великій кількості
/// рівновіддалених вузлів краще кусково-поліноміальне інтерполювання (сплайни) — ефект Рунге.
/// </summary>
public static class LagrangePolynomial
{
    public static double Evaluate(double[] x, double[] y, double t)
    {
        double sum = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double term = y[i];
            for (int j = 0; j < x.Length; j++)
            {
                if (j == i) continue;
                term *= (t - x[j]) / (x[i] - x[j]);
            }
            sum += term;
        }
        return sum;
    }
}

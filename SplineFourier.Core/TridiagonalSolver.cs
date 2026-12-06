namespace SplineFourier.Core;

/// <summary>
/// Розв'язання системи лінійних рівнянь із тридіагональною матрицею методом прогонки
/// (п. 7.8 підручника). Замість повної матриці N×N зберігаємо лише три діагоналі.
/// </summary>
public static class TridiagonalSolver
{
    /// <summary>
    /// Розв'язує систему lower[i]*x[i-1] + diag[i]*x[i] + upper[i]*x[i+1] = rhs[i].
    /// Усі масиви мають однакову довжину N; lower[0] та upper[N-1] не використовуються.
    /// </summary>
    public static double[] Progonka(double[] lower, double[] diag, double[] upper, double[] rhs)
    {
        int n = diag.Length;
        if (lower.Length != n || upper.Length != n || rhs.Length != n)
            throw new ArgumentException("Усі чотири масиви мають бути однакової довжини.");

        var x = new double[n];
        if (n == 0) return x;

        var alp = new double[n];   // прогоночні коефіцієнти α
        var bet = new double[n];   // прогоночні коефіцієнти β

        // Прямий хід: x[i] = α[i]*x[i+1] + β[i]
        alp[0] = -upper[0] / diag[0];
        bet[0] = rhs[0] / diag[0];
        for (int i = 1; i < n; i++)
        {
            double r = diag[i] + lower[i] * alp[i - 1];
            alp[i] = i < n - 1 ? -upper[i] / r : 0.0;
            bet[i] = (rhs[i] - lower[i] * bet[i - 1]) / r;
        }

        // Зворотний хід
        x[n - 1] = bet[n - 1];
        for (int i = n - 2; i >= 0; i--)
            x[i] = alp[i] * x[i + 1] + bet[i];

        return x;
    }
}

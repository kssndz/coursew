namespace SplineFourier.Core;

/// <summary>
/// Природний кубічний сплайн: друга похідна на краях дорівнює нулю (c[0] = c[N] = 0).
/// На інтервалі [x[i-1], x[i]], i = 1..N:
/// s_i(x) = a[i] + b[i]*(x-x[i]) + c[i]/2*(x-x[i])^2 + d[i]/6*(x-x[i])^3.
/// Масиви H, A, B, C, D індексуються від 1 (номер інтервалу); C має також індекс 0.
/// </summary>
public sealed class CubicSpline
{
    public double[] X { get; }
    public double[] Y { get; }
    public double[] H { get; }
    public double[] A { get; }
    public double[] B { get; }
    public double[] C { get; }
    public double[] D { get; }

    /// <summary>Кількість інтервалів N = (кількість вузлів − 1).</summary>
    public int IntervalCount => X.Length - 1;

    public CubicSpline(double[] x, double[] y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        if (x.Length != y.Length)
            throw new ArgumentException("Масиви x та y мають бути однакової довжини.");
        if (x.Length < 2)
            throw new ArgumentException("Потрібно щонайменше два вузли.");
        for (int i = 1; i < x.Length; i++)
            if (!(x[i] > x[i - 1]))
                throw new ArgumentException("Вузли мають строго зростати.");

        X = (double[])x.Clone();
        Y = (double[])y.Clone();

        int n = X.Length - 1;
        H = new double[n + 1];
        A = new double[n + 1];
        B = new double[n + 1];
        C = new double[n + 1];
        D = new double[n + 1];

        // Кроки h[i] та коефіцієнти a[i] = y[i]
        A[0] = Y[0];
        for (int i = 1; i <= n; i++)
        {
            H[i] = X[i] - X[i - 1];
            A[i] = Y[i];
        }

        // Тридіагональна система для c[1..N-1], розв'язується прогонкою
        int m = n - 1;
        if (m >= 1)
        {
            var lower = new double[m];
            var diag = new double[m];
            var upper = new double[m];
            var rhs = new double[m];
            for (int k = 0; k < m; k++)
            {
                int i = k + 1;
                diag[k] = 2 * (H[i] + H[i + 1]);
                rhs[k] = 6 * ((Y[i + 1] - Y[i]) / H[i + 1] - (Y[i] - Y[i - 1]) / H[i]);
                if (k > 0) lower[k] = H[i];
                if (k < m - 1) upper[k] = H[i + 1];
            }
            double[] sol = TridiagonalSolver.Progonka(lower, diag, upper, rhs);
            for (int k = 0; k < m; k++) C[k + 1] = sol[k];
        }
        C[0] = 0;
        C[n] = 0;

        // Коефіцієнти d[i] та b[i] виражаються через знайдені c[i]
        for (int i = 1; i <= n; i++)
        {
            D[i] = (C[i] - C[i - 1]) / H[i];
            B[i] = H[i] * C[i] / 2 - H[i] * H[i] * D[i] / 6 + (Y[i] - Y[i - 1]) / H[i];
        }
    }

    /// <summary>Значення сплайна в точці t (поза [x0, xN] продовжується крайнім многочленом).</summary>
    public double Evaluate(double t)
    {
        int i = FindInterval(t);
        double dx = t - X[i];
        return A[i] + dx * (B[i] + dx * (C[i] / 2 + dx * D[i] / 6));
    }

    // Бінарний пошук найменшого i з t <= x[i], i = 1..N.
    private int FindInterval(double t)
    {
        int lo = 1, hi = IntervalCount;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (t <= X[mid]) hi = mid; else lo = mid + 1;
        }
        return lo;
    }
}

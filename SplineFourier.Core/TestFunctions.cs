namespace SplineFourier.Core;

/// <summary>Функція для інтерполювання сплайном з рекомендованими параметрами (текст — щоб можна було писати "2π").</summary>
public sealed record InterpolationFunction(
    string Name, string Formula, Func<double, double> F,
    string DefaultA, string DefaultB, int DefaultNodes);

/// <summary>Функція для розкладу в ряд Фур'є на [−L, L]; F(x, L) залежить від півперіоду.</summary>
public sealed record PeriodicFunction(
    string Name, string Formula, Func<double, double, double> F, string Note);

public static class TestFunctions
{
    public static IReadOnlyList<InterpolationFunction> Interpolation { get; } =
    [
        new("Функція Рунге", "1 / (1 + 25x²)", x => 1.0 / (1.0 + 25 * x * x), "-1", "1", 11),
        new("Синус", "sin(x)", Math.Sin, "0", "2π", 9),
        new("Гауссіана", "exp(−x²)", x => Math.Exp(-x * x), "-3", "3", 9),
        new("Модуль", "|x|", Math.Abs, "-1", "1", 9),
        new("Коливання", "x·sin(3x)", x => x * Math.Sin(3 * x), "-3", "3", 13),
    ];

    public static IReadOnlyList<PeriodicFunction> Periodic { get; } =
    [
        new("Меандр", "−1 при x<0, +1 при x>0",
            (x, l) => x < 0 ? -1.0 : (x > 0 ? 1.0 : 0.0),
            "У точці розриву ряд дає перекид близько 9 % (явище Гіббса) — він не зникає при збільшенні N."),
        new("Пилка", "x / L",
            (x, l) => x / l,
            "На краях проміжку функція стрибає з +1 до −1, тому знову видно явище Гіббса."),
        new("Трикутна хвиля", "|x| / L",
            (x, l) => Math.Abs(x) / l,
            "Функція неперервна, тож ряд збігається швидко: коефіцієнти спадають як 1/n²."),
        new("Парабола", "(x / L)²",
            (x, l) => (x / l) * (x / l),
            "Неперервна й гладка всередині проміжку, збіжність швидка."),
        new("Прямокутний імпульс", "1 при −L/2 < x ≤ L/2, інакше 0",
            (x, l) => x > -l / 2 && x <= l / 2 ? 1.0 : 0.0,
            "Амплітудний спектр: c1 ≈ 2/π, c3 ≈ 2/(3π), c5 ≈ 2/(5π), парні гармоніки ≈ 0. Біля двох розривів видно перекиди."),
    ];
}

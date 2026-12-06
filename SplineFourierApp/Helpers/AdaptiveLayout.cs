namespace SplineFourierApp.Helpers;

/// <summary>
/// Один XAML для двох форм-факторів: на широкому вікні (Windows, iPad) панель керування стоїть
/// ліворуч від графіка, на вузькому (iPhone у портреті) — над ним.
/// </summary>
public static class AdaptiveLayout
{
    public const double WideBreakpoint = 900;

    public static void Apply(Grid root, View controls, View chartCard, GraphicsView plot, bool wide)
    {
        root.ColumnDefinitions.Clear();
        root.RowDefinitions.Clear();

        if (wide)
        {
            root.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(370)));
            root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetRow(controls, 0); Grid.SetColumn(controls, 0);
            Grid.SetRow(chartCard, 0); Grid.SetColumn(chartCard, 1);
            plot.HeightRequest = 460;
        }
        else
        {
            root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetRow(controls, 0); Grid.SetColumn(controls, 0);
            Grid.SetRow(chartCard, 1); Grid.SetColumn(chartCard, 0);
            plot.HeightRequest = 320;
        }
    }
}

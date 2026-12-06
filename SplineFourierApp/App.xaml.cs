namespace SplineFourierApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell()) { Title = "Сплайни та ряди Фур'є" };
#if WINDOWS
        // Розмір вікна має сенс лише на десктопі; на iPhone додаток завжди на весь екран.
        window.Width = 1180;
        window.Height = 780;
        window.MinimumWidth = 480;
        window.MinimumHeight = 560;
#endif
        return window;
    }
}

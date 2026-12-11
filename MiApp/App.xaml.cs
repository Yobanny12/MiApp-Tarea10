namespace MiApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Page inicio = AuthService.TieneToken() ? new ProfilePage() : new LoginPage();
        return new Window(inicio);
    }
}
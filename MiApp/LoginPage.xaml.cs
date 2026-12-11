using CommunityToolkit.Maui.Alerts;

namespace MiApp;   // <- el mismo namespace que en AuthService.cs

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Tarea 10, req. 2: suscribirse a ConnectivityChanged
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
        ActualizarBanner();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
    }

    void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
        => MainThread.BeginInvokeOnMainThread(ActualizarBanner);

    void ActualizarBanner()
        => BannerSinConexion.IsVisible = Connectivity.Current.NetworkAccess != NetworkAccess.Internet;

    async void OnLoginClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        ReintentarButton.IsVisible = false;

        // Validación de campos vacíos
        if (string.IsNullOrWhiteSpace(UsuarioEntry.Text) || string.IsNullOrWhiteSpace(PasswordEntry.Text))
        {
            MostrarError("Escribe tu usuario y contraseña.", reintentar: false);
            return;
        }

        try
        {
            Cargando.IsVisible = Cargando.IsRunning = true;
            LoginButton.IsEnabled = false;

            await AuthService.LoginAsync(UsuarioEntry.Text.Trim(), PasswordEntry.Text);

            // Tarea 10, req. 4: notificación al completar la operación
            await Toast.Make("Inicio de sesión exitoso").Show();

            Application.Current!.Windows[0].Page = new ProfilePage();
        }
        catch (ApiException ex)
        {
            MostrarError(ex.Message, reintentar: true);
        }
        finally
        {
            Cargando.IsVisible = Cargando.IsRunning = false;
            LoginButton.IsEnabled = true;
        }
    }

    void MostrarError(string mensaje, bool reintentar)
    {
        ErrorLabel.Text = mensaje;
        ErrorLabel.IsVisible = true;
        ReintentarButton.IsVisible = reintentar;   // botón Reintentar (req. 3)
    }
}

using CommunityToolkit.Maui.Alerts;

namespace MiApp;   // <- el mismo namespace que en AuthService.cs

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
        ActualizarBanner();
        await CargarPerfilAsync();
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

    async Task CargarPerfilAsync()
    {
        ErrorLabel.IsVisible = false;
        ReintentarButton.IsVisible = false;

        try
        {
            Cargando.IsVisible = Cargando.IsRunning = true;

            var perfil = await AuthService.ObtenerPerfilAsync();   // GET /auth/me con Bearer

            NombreLabel.Text = perfil.Nombre;
            UsuarioLabel.Text = "@" + perfil.Usuario;
            EmailLabel.Text = perfil.Email;
            if (!string.IsNullOrEmpty(perfil.Imagen))
                FotoImage.Source = ImageSource.FromUri(new Uri(perfil.Imagen));

            await Toast.Make("Perfil cargado").Show();   // notificación al completar
        }
        catch (SesionExpiradaException ex)
        {
            AuthService.CerrarSesion();
            await Toast.Make(ex.Message).Show();
            Application.Current!.Windows[0].Page = new LoginPage();
        }
        catch (ApiException ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
            ReintentarButton.IsVisible = true;
        }
        finally
        {
            Cargando.IsVisible = Cargando.IsRunning = false;
        }
    }

    async void OnReintentarClicked(object? sender, EventArgs e) => await CargarPerfilAsync();

    void OnCerrarSesionClicked(object? sender, EventArgs e)
    {
        AuthService.CerrarSesion();   // SecureStorage.Remove + Preferences.Remove
        Application.Current!.Windows[0].Page = new LoginPage();
    }
}

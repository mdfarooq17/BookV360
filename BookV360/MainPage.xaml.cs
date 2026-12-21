namespace BookV360;
public partial class MainPage : ContentPage
{
    private Uri? server;
    public MainPage()
    {
        InitializeComponent();
        var saved = Preferences.Default.Get("BookV360.Server", "");
#if DEBUG
        if (string.IsNullOrWhiteSpace(saved)) saved = DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5080/" : "http://localhost:5080/";
#endif
        if (TryServer(saved, out var address)) { server = address; Open(""); }
        else Failure.IsVisible = true;
    }
    private static bool TryServer(string? value, out Uri? address)
    {
        address = null;
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo)) return false;
#if DEBUG
        if (uri.Scheme != "https" && uri.Scheme != "http") return false;
#else
        if (uri.Scheme != "https") return false;
#endif
        address = new Uri(uri.GetLeftPart(UriPartial.Authority) + "/");
        return true;
    }
    private void Open(string path)
    {
        if (server is null) { Failure.IsVisible = true; return; }
        Failure.IsVisible = false;
        Portal.Source = new Uri(server, path).AbsoluteUri;
    }
    private async void ConfigureServer(object sender, EventArgs e)
    {
        var value = await DisplayPromptAsync("BookV360 server", "Enter your backend URL. Use HTTPS for production.", initialValue: server?.AbsoluteUri ?? "", keyboard: Keyboard.Url);
        if (value is null) return;
        if (!TryServer(value, out var address)) { await DisplayAlertAsync("Invalid address", "Enter a valid server URL.", "OK"); return; }
        server = address;
        Preferences.Default.Set("BookV360.Server", server!.AbsoluteUri);
        Open("");
    }
    private void OnNavigating(object sender, WebNavigatingEventArgs e)
    {
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var target) || server is null || target.GetLeftPart(UriPartial.Authority) != server.GetLeftPart(UriPartial.Authority))
        { e.Cancel = true; return; }
        Busy.IsVisible = Busy.IsRunning = true;
        Failure.IsVisible = false;
    }
    private void OnNavigated(object sender, WebNavigatedEventArgs e)
    {
        Busy.IsVisible = Busy.IsRunning = false;
        Failure.IsVisible = e.Result != WebNavigationResult.Success;
    }
    private void Retry(object sender, EventArgs e) => Open("");
    private void Home(object sender, EventArgs e) => Open("");
    private void Events(object sender, EventArgs e) => Open("portal/events");
    private void Tickets(object sender, EventArgs e) => Open("portal/tickets");
    private void Profile(object sender, EventArgs e) => Open("portal/profile");
    protected override bool OnBackButtonPressed()
    {
        if (Portal.CanGoBack) { Portal.GoBack(); return true; }
        return base.OnBackButtonPressed();
    }
}
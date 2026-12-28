namespace Stuar.IO.App;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();

#if DEBUG
        // Solo para pruebas: abrir directamente una página, p. ej.
        // SIMCTL_CHILD_STUARIO_START_PATH=/prediccion xcrun simctl launch <simulador> io.stuar.app
        if (Environment.GetEnvironmentVariable("STUARIO_START_PATH") is { Length: > 0 } startPath)
        {
            blazorWebView.StartPath = startPath;
        }
#endif
    }
}

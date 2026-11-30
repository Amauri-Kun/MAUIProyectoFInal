namespace MoneyTrackApp.Helpers;

public static class ApiConstants
{
    /// <summary>
    /// Emulador Android → 10.0.2.2 (alias de localhost del PC).
    /// Dispositivo físico → cambia a la IP LAN de tu PC, p.ej. http://192.168.x.x:5142/
    /// </summary>
#if ANDROID
    // public const string BaseUrl = "http://10.0.2.2:5142/";
    public const string BaseUrl = "http://192.168.1.67:5142/";
#else
    public const string BaseUrl = "http://localhost:5142/";
#endif

    /// <summary>
    /// Opcional: si está vacío se usa diagnóstico local.
    /// </summary>
    public const string OpenAiApiKey = "";
}

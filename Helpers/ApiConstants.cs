namespace MoneyTrackApp.Helpers;

public static class ApiConstants
{
    /// <summary>
    /// Emulador Android → 10.0.2.2 (alias de localhost del PC).
    /// Dispositivo físico → IP LAN de tu PC, p.ej. http://192.168.x.x:5223/
    /// </summary>
#if ANDROID
    // public const string BaseUrl = "http://10.0.2.2:5223/";
    public const string BaseUrl = "http://192.168.1.67:5223/";
#else
    public const string BaseUrl = "http://localhost:5223/";
#endif

    /// <summary>
    /// Placeholder mientras no exista el flujo real POST /api/auth/google.
    /// Reemplazar / sobrescribir con el UID real al guardar sesión.
    /// </summary>
    public const string DevFirebaseUid = "dev-firebase-uid-placeholder";

    /// <summary>
    /// Opcional: si está vacío se usa diagnóstico local.
    /// </summary>
    public const string OpenAiApiKey = "";
}

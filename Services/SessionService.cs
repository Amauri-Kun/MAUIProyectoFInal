using MoneyTrackApp.Helpers;

namespace MoneyTrackApp.Services;

public class SessionService
{
    private string? _cachedUid;

    /// <summary>
    /// Flag síncrono para bootstrap de la app (CreateWindow).
    /// </summary>
    public bool IsLoggedIn => Preferences.Default.Get(SessionKeys.HasSession, false);

    /// <summary>
    /// UID para rutas/body de la API. Preferencia: sesión guardada; si no, placeholder de desarrollo.
    /// </summary>
    public string FirebaseUid
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_cachedUid))
                return _cachedUid;

            var fromPrefs = Preferences.Default.Get(SessionKeys.FirebaseUid, string.Empty);
            if (!string.IsNullOrWhiteSpace(fromPrefs))
            {
                _cachedUid = fromPrefs;
                return fromPrefs;
            }

            return ApiConstants.DevFirebaseUid;
        }
    }

    public string UserName => Preferences.Default.Get(SessionKeys.UserName, string.Empty);
    public string UserEmail => Preferences.Default.Get(SessionKeys.UserEmail, string.Empty);
    public string UserPhoto => Preferences.Default.Get(SessionKeys.UserPhoto, string.Empty);

    public async Task SaveSessionAsync(
        string firebaseUid,
        string? nombre = null,
        string? email = null,
        string? fotoUrl = null,
        string? idToken = null)
    {
        var uid = string.IsNullOrWhiteSpace(firebaseUid)
            ? ApiConstants.DevFirebaseUid
            : firebaseUid.Trim();

        await SecureStorage.Default.SetAsync(SessionKeys.FirebaseUid, uid);
        if (!string.IsNullOrWhiteSpace(idToken))
            await SecureStorage.Default.SetAsync(SessionKeys.IdToken, idToken);

        Preferences.Default.Set(SessionKeys.FirebaseUid, uid);
        Preferences.Default.Set(SessionKeys.HasSession, true);

        if (!string.IsNullOrWhiteSpace(nombre))
            Preferences.Default.Set(SessionKeys.UserName, nombre);
        if (!string.IsNullOrWhiteSpace(email))
            Preferences.Default.Set(SessionKeys.UserEmail, email);
        // Guardar siempre la foto (vacío limpia); evita quedar con URL vieja.
        Preferences.Default.Set(SessionKeys.UserPhoto, fotoUrl?.Trim() ?? string.Empty);

        _cachedUid = uid;
    }

    public async Task ClearSessionAsync()
    {
        try { SecureStorage.Default.Remove(SessionKeys.FirebaseUid); } catch { /* ignore */ }
        try { SecureStorage.Default.Remove(SessionKeys.IdToken); } catch { /* ignore */ }

        Preferences.Default.Remove(SessionKeys.FirebaseUid);
        Preferences.Default.Set(SessionKeys.HasSession, false); // explícito: evita estado ambiguo tras Remove
        Preferences.Default.Remove(SessionKeys.UserName);
        Preferences.Default.Remove(SessionKeys.UserEmail);
        Preferences.Default.Remove(SessionKeys.UserPhoto);

        _cachedUid = null;
        await Task.CompletedTask;
    }

    public string UsuarioPath(string relative)
        => $"api/usuario/{Uri.EscapeDataString(FirebaseUid)}/{relative.TrimStart('/')}";
}

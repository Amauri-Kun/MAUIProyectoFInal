using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class CuentaFormViewModel : BaseViewModel, IQueryAttributable
{
    private readonly CuentaApiService _api;

    [ObservableProperty] private int idCuenta;
    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string tipoSeleccionado = "Efectivo";
    [ObservableProperty] private string saldoTexto = "0";
    [ObservableProperty] private bool esEdicion;

    public ObservableCollection<string> TiposCuenta { get; } = new()
    {
        "Efectivo",
        "Débito",
        "Crédito",
        "Ahorro",
        "Inversión"
    };

    public CuentaFormViewModel(CuentaApiService api)
    {
        _api = api;
        Title = "Nueva cuenta";
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("idCuenta", out var idObj) &&
            int.TryParse(idObj?.ToString(), out var id) && id > 0)
        {
            IdCuenta = id;
            EsEdicion = true;
            Title = "Editar cuenta";
        }

        if (query.TryGetValue("nombre", out var nombreObj))
            Nombre = Uri.UnescapeDataString(nombreObj?.ToString() ?? string.Empty);

        if (query.TryGetValue("tipo", out var tipoObj))
        {
            var tipo = Uri.UnescapeDataString(tipoObj?.ToString() ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(tipo))
            {
                if (!TiposCuenta.Contains(tipo))
                    TiposCuenta.Add(tipo);
                TipoSeleccionado = tipo;
            }
        }

        if (query.TryGetValue("saldo", out var saldoObj))
            SaldoTexto = Uri.UnescapeDataString(saldoObj?.ToString() ?? "0");
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (string.IsNullOrWhiteSpace(Nombre))
        {
            await Shell.Current.DisplayAlertAsync("Validación", "Ingresa el nombre de la cuenta.", "OK");
            return;
        }

        if (!decimal.TryParse(SaldoTexto, NumberStyles.Number, CultureInfo.InvariantCulture, out var saldo) &&
            !decimal.TryParse(SaldoTexto, out saldo))
        {
            await Shell.Current.DisplayAlertAsync("Validación", "Ingresa un saldo válido.", "OK");
            return;
        }

        var dto = new CuentaWriteDto
        {
            Nombre = Nombre.Trim(),
            TipoCuenta = TipoSeleccionado,
            SaldoInicial = saldo
        };

        await RunBusyAsync(async () =>
        {
            if (EsEdicion)
                await _api.UpdateAsync(IdCuenta, dto);
            else
                await _api.CreateAsync(dto);

            await Shell.Current.GoToAsync("..");
        });
    }

    [RelayCommand]
    private async Task CancelarAsync() => await Shell.Current.GoToAsync("..");
}

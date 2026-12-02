using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Helpers;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class MovimientoFormViewModel : BaseViewModel, IQueryAttributable
{
    private readonly MovimientoApiService _movimientoApi;
    private readonly CategoriaApiService _categoriaApi;
    private readonly CuentaApiService _cuentaApi;

    [ObservableProperty] private int idMovimiento;
    [ObservableProperty] private string? descripcion;
    [ObservableProperty] private string montoTexto = string.Empty;
    [ObservableProperty] private DateTime fecha = DateTime.Today;
    [ObservableProperty] private string tipoSeleccionado = "Gasto";
    [ObservableProperty] private CategoriaDto? categoriaSeleccionada;
    [ObservableProperty] private CuentaDto? cuentaSeleccionada;
    [ObservableProperty] private bool esEdicion;

    public ObservableCollection<CategoriaDto> Categorias { get; } = new();
    public ObservableCollection<CuentaDto> Cuentas { get; } = new();
    public ObservableCollection<string> Tipos { get; } = new() { "Gasto", "Ingreso", "Ahorro" };

    public MovimientoFormViewModel(
        MovimientoApiService movimientoApi,
        CategoriaApiService categoriaApi,
        CuentaApiService cuentaApi)
    {
        _movimientoApi = movimientoApi;
        _categoriaApi = categoriaApi;
        _cuentaApi = cuentaApi;
        Title = "Nuevo movimiento";
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("idMovimiento", out var idObj))
        {
            var raw = idObj?.ToString();
            if (int.TryParse(raw, out var id) && id > 0)
            {
                IdMovimiento = id;
                EsEdicion = true;
                Title = "Editar movimiento";
            }
        }

        if (query.TryGetValue("tipo", out var tipoObj))
        {
            var tipo = Uri.UnescapeDataString(tipoObj?.ToString() ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(tipo))
                TipoSeleccionado = tipo;
        }
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            var categorias = await _categoriaApi.GetAllAsync();
            var cuentas = await _cuentaApi.GetAllAsync();

            Categorias.Clear();
            foreach (var c in categorias.Where(x => x.Activa))
                Categorias.Add(c);

            Cuentas.Clear();
            foreach (var c in cuentas)
                Cuentas.Add(c);

            if (IdMovimiento > 0)
            {
                var mov = await _movimientoApi.GetByIdAsync(IdMovimiento);
                if (mov is not null)
                {
                    Descripcion = mov.Descripcion;
                    MontoTexto = mov.Monto.ToString("0.##", CultureInfo.CurrentCulture);
                    Fecha = mov.Fecha;
                    TipoSeleccionado = mov.Tipo;
                    CategoriaSeleccionada = Categorias.FirstOrDefault(c => c.IdCategoria == mov.IdCategoria);
                    CuentaSeleccionada = Cuentas.FirstOrDefault(c => c.IdCuenta == mov.IdCuenta);
                }
            }
            else
            {
                CategoriaSeleccionada ??= Categorias.FirstOrDefault(c =>
                    string.Equals(c.Tipo, TipoSeleccionado, StringComparison.OrdinalIgnoreCase));
                CuentaSeleccionada ??= Cuentas.FirstOrDefault();
            }
        });
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (!TryParseMonto(MontoTexto, out var monto) || monto <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Validación", "Ingresa un monto válido mayor a 0.", "OK");
            return;
        }

        if (CategoriaSeleccionada is null || CuentaSeleccionada is null)
        {
            await Shell.Current.DisplayAlertAsync("Validación", "Selecciona categoría y cuenta.", "OK");
            return;
        }

        var dto = new MovimientoWriteDto
        {
            IdCategoria = CategoriaSeleccionada.IdCategoria,
            IdCuenta = CuentaSeleccionada.IdCuenta,
            Descripcion = Descripcion,
            Monto = monto,
            Fecha = Fecha,
            Tipo = TipoSeleccionado
        };

        try
        {
            IsBusy = true;
            HasError = false;
            ErrorMessage = null;

            if (EsEdicion)
                await _movimientoApi.UpdateAsync(IdMovimiento, dto);
            else
                await _movimientoApi.CreateAsync(dto);

            WeakReferenceMessenger.Default.Send(new MovimientosChangedMessage());
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
            await Shell.Current.DisplayAlertAsync("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static bool TryParseMonto(string? texto, out decimal monto)
    {
        monto = 0;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        var raw = texto.Trim();
        return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.CurrentCulture, out monto)
            || decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out monto);
    }

    [RelayCommand]
    private async Task CancelarAsync() => await Shell.Current.GoToAsync("..");
}

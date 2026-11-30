using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;
using MoneyTrackApp.Views;

namespace MoneyTrackApp.ViewModels;

public partial class PresupuestosViewModel : BaseViewModel
{
    private readonly PresupuestoApiService _api;
    private readonly CuentaApiService _cuentaApi;
    private List<PresupuestoVsGastoDto> _todos = new();

    [ObservableProperty] private decimal presupuestoTotal;
    [ObservableProperty] private decimal gastadoTotal;
    [ObservableProperty] private decimal disponibleTotal;
    [ObservableProperty] private double porcentajeUsado;
    [ObservableProperty] private string mesEtiqueta = DateTime.Now.ToString("MMMM yyyy");
    [ObservableProperty] private string filtro = "Todos";

    public ObservableCollection<PresupuestoVsGastoDto> Presupuestos { get; } = new();
    public ObservableCollection<CuentaDto> Cuentas { get; } = new();

    public PresupuestosViewModel(PresupuestoApiService api, CuentaApiService cuentaApi)
    {
        _api = api;
        _cuentaApi = cuentaApi;
        Title = "Presupuesto";
        var m = DateTime.Now.ToString("MMMM yyyy");
        MesEtiqueta = char.ToUpper(m[0]) + m[1..];
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            var ahora = DateTime.Now;
            _todos = await _api.GetVsGastoAsync(ahora.Month, ahora.Year);
            PresupuestoTotal = _todos.Sum(p => p.Limite);
            GastadoTotal = _todos.Sum(p => p.Gastado);
            DisponibleTotal = PresupuestoTotal - GastadoTotal;
            PorcentajeUsado = PresupuestoTotal <= 0 ? 0 : (double)(GastadoTotal / PresupuestoTotal);
            AplicarFiltro();

            var cuentas = await _cuentaApi.GetAllAsync();
            Cuentas.Clear();
            foreach (var c in cuentas.OrderBy(x => x.Nombre))
                Cuentas.Add(c);
        });
    }

    [RelayCommand]
    private void CambiarFiltro(string filtro)
    {
        Filtro = filtro;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        IEnumerable<PresupuestoVsGastoDto> query = _todos;
        if (Filtro.StartsWith("En rango", StringComparison.OrdinalIgnoreCase))
            query = query.Where(p => !p.EnAlerta);
        else if (Filtro.StartsWith("Por agotar", StringComparison.OrdinalIgnoreCase))
            query = query.Where(p => p.EnAlerta);

        Presupuestos.Clear();
        foreach (var p in query.OrderByDescending(x => x.PorcentajeUsado))
            Presupuestos.Add(p);
    }

    [RelayCommand]
    private async Task NuevaCategoriaAsync()
    {
        await Shell.Current.GoToAsync(nameof(CategoriaFormPage));
    }

    [RelayCommand]
    private async Task EditarCategoriaAsync(PresupuestoVsGastoDto? item)
    {
        if (item is null) return;

        var nombre = Uri.EscapeDataString(item.NombreCategoria ?? string.Empty);
        var limite = Uri.EscapeDataString(item.Limite.ToString(CultureInfo.InvariantCulture));
        var ruta =
            $"{nameof(CategoriaFormPage)}" +
            $"?idPresupuesto={item.IdPresupuesto}" +
            $"&idCategoria={item.IdCategoria}" +
            $"&nombre={nombre}" +
            $"&limite={limite}" +
            $"&mes={item.Mes}" +
            $"&anio={item.Anio}";

        await Shell.Current.GoToAsync(ruta);
    }

    [RelayCommand]
    private async Task NuevaCuentaAsync()
    {
        await Shell.Current.GoToAsync(nameof(CuentaFormPage));
    }

    [RelayCommand]
    private async Task EditarCuentaAsync(CuentaDto? item)
    {
        if (item is null) return;

        var nombre = Uri.EscapeDataString(item.Nombre ?? string.Empty);
        var tipo = Uri.EscapeDataString(item.TipoCuenta ?? string.Empty);
        var saldo = Uri.EscapeDataString(item.SaldoInicial.ToString(CultureInfo.InvariantCulture));
        var ruta =
            $"{nameof(CuentaFormPage)}" +
            $"?idCuenta={item.IdCuenta}" +
            $"&nombre={nombre}" +
            $"&tipo={tipo}" +
            $"&saldo={saldo}";

        await Shell.Current.GoToAsync(ruta);
    }
}

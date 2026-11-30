using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly DashboardApiService _dashboardApi;
    private readonly MovimientoApiService _movimientoApi;

    [ObservableProperty] private decimal balance;
    [ObservableProperty] private decimal totalIngresos;
    [ObservableProperty] private decimal totalGastos;
    [ObservableProperty] private string mesActual = DateTime.Now.ToString("MMMM");

    public ObservableCollection<GastoPorCategoriaDto> GastosPorCategoria { get; } = new();
    public ObservableCollection<MovimientoConCategoriaDto> MovimientosRecientes { get; } = new();

    public DashboardViewModel(DashboardApiService dashboardApi, MovimientoApiService movimientoApi)
    {
        _dashboardApi = dashboardApi;
        _movimientoApi = movimientoApi;
        Title = "Dashboard";
        MesActual = char.ToUpper(MesActual[0]) + MesActual[1..];
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            var resumen = await _dashboardApi.GetResumenAsync();
            if (resumen is null) return;

            Balance = resumen.Balance;
            TotalIngresos = resumen.TotalIngresos;
            TotalGastos = resumen.TotalGastos;

            GastosPorCategoria.Clear();
            foreach (var g in resumen.GastosPorCategoria.OrderByDescending(x => x.Total))
                GastosPorCategoria.Add(g);

            var movimientos = await _movimientoApi.GetConCategoriaAsync();
            MovimientosRecientes.Clear();
            foreach (var m in movimientos.OrderByDescending(x => x.Fecha).Take(5))
                MovimientosRecientes.Add(m);
        });
    }

    [RelayCommand]
    private async Task IrANuevoIngresoAsync()
    {
        await Shell.Current.GoToAsync($"MovimientoFormPage?tipo=Ingreso");
    }

    [RelayCommand]
    private async Task IrANuevoGastoAsync()
    {
        await Shell.Current.GoToAsync($"MovimientoFormPage?tipo=Gasto");
    }

    [RelayCommand]
    private async Task IrANuevoAhorroAsync()
    {
        await Shell.Current.DisplayAlertAsync(
            "Ahorro",
            "El tipo Ahorro existe como clase de dominio (herencia de MovimientoBase, hermana de Gasto e Ingreso). El flujo UI completo se conectará con el formulario.",
            "OK");
    }

    [RelayCommand]
    private async Task VerTodosMovimientosAsync()
    {
        await Shell.Current.GoToAsync("//MovimientosPage");
    }
}
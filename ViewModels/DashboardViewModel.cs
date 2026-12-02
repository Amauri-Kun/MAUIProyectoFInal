
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly MovimientoApiService _movimientoApi;
    private List<MovimientoConCategoriaDto> _todos = new();

    [ObservableProperty] private decimal balance;
    [ObservableProperty] private decimal totalIngresos;
    [ObservableProperty] private decimal totalGastos;
    [ObservableProperty] private decimal totalAhorros;

    [ObservableProperty] private bool esMensual = true;
    [ObservableProperty] private DateTime fechaReferencia =
        new(DateTime.Today.Year, DateTime.Today.Month, 1);

    [ObservableProperty] private string periodoEtiqueta = string.Empty;

    [ObservableProperty] private Color colorMensual =
        Color.FromArgb("#046C4E");

    [ObservableProperty] private Color colorAnual =
        Color.FromArgb("#64748B");

    [ObservableProperty] private FontAttributes attrMensual =
        FontAttributes.Bold;

    [ObservableProperty] private FontAttributes attrAnual =
        FontAttributes.None;

    public ObservableCollection<GastoPorCategoriaDto>
        GastosPorCategoria { get; } = new();

    public ObservableCollection<MovimientoConCategoriaDto>
        MovimientosRecientes { get; } = new();

    public DashboardViewModel(MovimientoApiService movimientoApi)
    {
        _movimientoApi = movimientoApi;
        Title = "Inicio";

        ActualizarEstilosPeriodo();
        ActualizarEtiquetaPeriodo();
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            _todos = await _movimientoApi.GetConCategoriaAsync();
            AplicarPeriodo();
        });
    }

    [RelayCommand]
    private void SeleccionarMensual()
    {
        if (EsMensual) return;

        EsMensual = true;
        ActualizarEstilosPeriodo();
        ActualizarEtiquetaPeriodo();
        AplicarPeriodo();
    }

    [RelayCommand]
    private void SeleccionarAnual()
    {
        if (!EsMensual) return;

        EsMensual = false;
        ActualizarEstilosPeriodo();
        ActualizarEtiquetaPeriodo();
        AplicarPeriodo();
    }

    [RelayCommand]
    private void PeriodoAnterior()
    {
        FechaReferencia = EsMensual
            ? FechaReferencia.AddMonths(-1)
            : FechaReferencia.AddYears(-1);

        ActualizarEtiquetaPeriodo();
        AplicarPeriodo();
    }

    [RelayCommand]
    private void PeriodoSiguiente()
    {
        FechaReferencia = EsMensual
            ? FechaReferencia.AddMonths(1)
            : FechaReferencia.AddYears(1);

        ActualizarEtiquetaPeriodo();
        AplicarPeriodo();
    }

    private void ActualizarEstilosPeriodo()
    {
        var activo = Color.FromArgb("#046C4E");
        var inactivo = Color.FromArgb("#64748B");

        ColorMensual = EsMensual ? activo : inactivo;
        ColorAnual = EsMensual ? inactivo : activo;

        AttrMensual = EsMensual
            ? FontAttributes.Bold
            : FontAttributes.None;

        AttrAnual = EsMensual
            ? FontAttributes.None
            : FontAttributes.Bold;
    }

    private void ActualizarEtiquetaPeriodo()
    {
        var culture = new CultureInfo("es-ES");

        if (EsMensual)
        {
            var mes = FechaReferencia.ToString("MMMM yyyy", culture);
            PeriodoEtiqueta = char.ToUpper(mes[0]) + mes[1..];
        }
        else
        {
            PeriodoEtiqueta = FechaReferencia.Year.ToString();
        }
    }

    private void AplicarPeriodo()
    {
        IEnumerable<MovimientoConCategoriaDto> query = _todos;

        if (EsMensual)
        {
            query = query.Where(m =>
                m.Fecha.Year == FechaReferencia.Year &&
                m.Fecha.Month == FechaReferencia.Month);
        }
        else
        {
            query = query.Where(m =>
                m.Fecha.Year == FechaReferencia.Year);
        }

        var delPeriodo = query.ToList();

        // Totales por tipo de movimiento
        TotalIngresos = delPeriodo
            .Where(m => m.EsIngreso)
            .Sum(m => m.Monto);

        TotalGastos = delPeriodo
            .Where(m => m.EsGasto)
            .Sum(m => m.Monto);

        TotalAhorros = delPeriodo
            .Where(m => m.EsAhorro)
            .Sum(m => m.Monto);

        // Balance disponible después de gastos y ahorros
        Balance = TotalIngresos - TotalGastos - TotalAhorros;

        // Gastos agrupados por categoría
        GastosPorCategoria.Clear();

        foreach (var g in delPeriodo
            .Where(m => m.EsGasto)
            .GroupBy(m => new
            {
                m.IdCategoria,
                m.NombreCategoria
            })
            .Select(g => new GastoPorCategoriaDto
            {
                IdCategoria = g.Key.IdCategoria,
                NombreCategoria = g.Key.NombreCategoria,
                Total = g.Sum(x => x.Monto)
            })
            .OrderByDescending(x => x.Total))
        {
            GastosPorCategoria.Add(g);
        }

        // Movimientos recientes: ingresos, gastos y ahorros
        MovimientosRecientes.Clear();

        foreach (var m in delPeriodo
            .OrderByDescending(x => x.Fecha)
            .Take(5))
        {
            MovimientosRecientes.Add(m);
        }
    }

    [RelayCommand]
    private async Task IrANuevoIngresoAsync()
    {
        await Shell.Current.GoToAsync(
            "MovimientoFormPage?tipo=Ingreso");
    }

    [RelayCommand]
    private async Task IrANuevoGastoAsync()
    {
        await Shell.Current.GoToAsync(
            "MovimientoFormPage?tipo=Gasto");
    }

    [RelayCommand]
    private async Task IrANuevoAhorroAsync()
    {
        await Shell.Current.GoToAsync(
            "MovimientoFormPage?tipo=Ahorro");
    }

    [RelayCommand]
    private async Task VerTodosMovimientosAsync()
    {
        await Shell.Current.GoToAsync("//MovimientosPage");
    }
}

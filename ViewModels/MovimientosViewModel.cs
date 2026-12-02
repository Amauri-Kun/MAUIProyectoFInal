
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class MovimientosViewModel : BaseViewModel
{
    private readonly MovimientoApiService _api;
    private List<MovimientoConCategoriaDto> _todos = new();

    [ObservableProperty] private string filtro = "Todos";
    [ObservableProperty] private string textoBusqueda = string.Empty;

    [ObservableProperty] private decimal ingresosMes;
    [ObservableProperty] private decimal gastosMes;
    [ObservableProperty] private decimal ahorrosMes;

    [ObservableProperty] private string contadorTodos = "Todos (0)";
    [ObservableProperty] private string contadorGastos = "Gastos (0)";
    [ObservableProperty] private string contadorIngresos = "Ingresos (0)";
    [ObservableProperty] private string contadorAhorros = "Ahorros (0)";

    public ObservableCollection<MovimientoConCategoriaDto> Movimientos { get; } = new();

    public MovimientosViewModel(MovimientoApiService api)
    {
        _api = api;
        Title = "Movimientos";
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            _todos = await _api.GetConCategoriaAsync();

            // Obtener únicamente los movimientos del mes actual
            var ahora = DateTime.Now;

            var movimientosMes = _todos.Where(m =>
                m.Fecha.Month == ahora.Month &&
                m.Fecha.Year == ahora.Year);

            // Calcular totales mensuales
            IngresosMes = movimientosMes
                .Where(m => m.EsIngreso)
                .Sum(m => m.Monto);

            GastosMes = movimientosMes
                .Where(m => m.EsGasto)
                .Sum(m => m.Monto);

            AhorrosMes = movimientosMes
                .Where(m => m.EsAhorro)
                .Sum(m => m.Monto);

            // Actualizar contadores de todos los movimientos
            ContadorTodos = $"Todos ({_todos.Count})";

            ContadorIngresos = $"Ingresos ({_todos.Count(m => m.EsIngreso)})";

            ContadorGastos = $"Gastos ({_todos.Count(m => m.EsGasto)})";

            ContadorAhorros = $"Ahorros ({_todos.Count(m => m.EsAhorro)})";

            // Aplicar filtro seleccionado
            AplicarFiltro();
        });
    }

    [RelayCommand]
    private void CambiarFiltro(string filtro)
    {
        Filtro = filtro;
        AplicarFiltro();
    }

    partial void OnTextoBusquedaChanged(string value) => AplicarFiltro();

    private void AplicarFiltro()
    {
        IEnumerable<MovimientoConCategoriaDto> query = _todos;

        // Filtrar por tipo de movimiento
        if (Filtro.Equals("Gastos", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.EsGasto);
        }
        else if (Filtro.Equals("Ingresos", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.EsIngreso);
        }
        else if (Filtro.Equals("Ahorros", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.EsAhorro);
        }

        // Buscar por descripción o categoría
        if (!string.IsNullOrWhiteSpace(TextoBusqueda))
        {
            var q = TextoBusqueda.Trim();

            query = query.Where(m =>
                (m.Descripcion?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                m.NombreCategoria.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        Movimientos.Clear();

        foreach (var m in query.OrderByDescending(x => x.Fecha))
        {
            Movimientos.Add(m);
        }
    }

    [RelayCommand]
    private async Task NuevoAsync()
    {
        await Shell.Current.GoToAsync("MovimientoFormPage");
    }

    [RelayCommand]
    private async Task EditarAsync(MovimientoConCategoriaDto? item)
    {
        if (item is null) return;

        await Shell.Current.GoToAsync(
            $"MovimientoFormPage?idMovimiento={item.IdMovimiento}");
    }

    [RelayCommand]
    private async Task EliminarAsync(MovimientoConCategoriaDto? item)
    {
        if (item is null) return;

        var ok = await Shell.Current.DisplayAlertAsync(
            "Eliminar",
            $"¿Eliminar «{item.Descripcion ?? item.NombreCategoria}»?",
            "Sí", "No");

        if (!ok) return;

        await RunBusyAsync(async () =>
        {
            await _api.DeleteAsync(item.IdMovimiento);
        });

        await CargarAsync();
    }
}

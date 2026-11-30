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
    [ObservableProperty] private string contadorTodos = "Todos (0)";
    [ObservableProperty] private string contadorGastos = "Gastos (0)";
    [ObservableProperty] private string contadorIngresos = "Ingresos (0)";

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
            IngresosMes = _todos.Where(m => m.EsIngreso).Sum(m => m.Monto);
            GastosMes = _todos.Where(m => !m.EsIngreso).Sum(m => m.Monto);
            ContadorTodos = $"Todos ({_todos.Count})";
            ContadorGastos = $"Gastos ({_todos.Count(m => !m.EsIngreso)})";
            ContadorIngresos = $"Ingresos ({_todos.Count(m => m.EsIngreso)})";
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

        if (Filtro.StartsWith("Gastos", StringComparison.OrdinalIgnoreCase))
            query = query.Where(m => !m.EsIngreso);
        else if (Filtro.StartsWith("Ingresos", StringComparison.OrdinalIgnoreCase))
            query = query.Where(m => m.EsIngreso);

        if (!string.IsNullOrWhiteSpace(TextoBusqueda))
        {
            var q = TextoBusqueda.Trim();
            query = query.Where(m =>
                (m.Descripcion?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                m.NombreCategoria.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        Movimientos.Clear();
        foreach (var m in query.OrderByDescending(x => x.Fecha))
            Movimientos.Add(m);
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
        await Shell.Current.GoToAsync($"MovimientoFormPage?idMovimiento={item.IdMovimiento}");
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

        // Fuera de RunBusyAsync para no quedar bloqueado por IsBusy
        await CargarAsync();
    }
}

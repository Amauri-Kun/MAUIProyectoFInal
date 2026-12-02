using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Helpers;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class MovimientosViewModel : BaseViewModel
{
    private readonly MovimientoApiService _api;
    private List<MovimientoConCategoriaDto> _todos = new();

    [ObservableProperty] private string filtro = "Todos";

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

        WeakReferenceMessenger.Default.Register<MovimientosChangedMessage>(this, static (r, _) =>
        {
            var vm = (MovimientosViewModel)r;
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await vm.CargarAsync();
            });
        });
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            _todos = await _api.GetConCategoriaAsync();
            ActualizarResumenYContadores();
            AplicarFiltro();
        });
    }

    [RelayCommand]
    private void CambiarFiltro(string filtro)
    {
        Filtro = filtro;
        AplicarFiltro();
    }

    private void ActualizarResumenYContadores()
    {
        var ahora = DateTime.Now;

        var movimientosMes = _todos.Where(m =>
            m.Fecha.Month == ahora.Month &&
            m.Fecha.Year == ahora.Year);

        IngresosMes = movimientosMes
            .Where(m => m.EsIngreso)
            .Sum(m => m.Monto);

        GastosMes = movimientosMes
            .Where(m => m.EsGasto)
            .Sum(m => m.Monto);

        AhorrosMes = movimientosMes
            .Where(m => m.EsAhorro)
            .Sum(m => m.Monto);

        ContadorTodos = $"Todos ({_todos.Count})";
        ContadorIngresos = $"Ingresos ({_todos.Count(m => m.EsIngreso)})";
        ContadorGastos = $"Gastos ({_todos.Count(m => m.EsGasto)})";
        ContadorAhorros = $"Ahorros ({_todos.Count(m => m.EsAhorro)})";
    }

    private void AplicarFiltro()
    {
        IEnumerable<MovimientoConCategoriaDto> query = _todos;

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

        var nombre = item.Descripcion ?? item.NombreCategoria;
        var ok = await Shell.Current.DisplayAlertAsync(
            "Eliminar",
            $"¿Eliminar \"{nombre}\"?",
            "Sí", "No");

        if (!ok) return;

        try
        {
            IsBusy = true;
            HasError = false;
            ErrorMessage = null;
            await _api.DeleteAsync(item.IdMovimiento);
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
            await Shell.Current.DisplayAlertAsync("Error", ex.Message, "OK");
            return;
        }
        finally
        {
            IsBusy = false;
        }

        await CargarAsync();
    }
}

namespace MoneyTrackApp.Repositories;

/// <summary>
/// Repositorio genérico in-memory (criterio 5).
/// </summary>
public class Repositorio<T> where T : class
{
    private readonly List<T> _items = new();

    public void Agregar(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
    }

    public void AgregarRango(IEnumerable<T> items)
    {
        foreach (var item in items)
            Agregar(item);
    }

    public IReadOnlyList<T> ObtenerTodos() => _items.AsReadOnly();

    public void Limpiar() => _items.Clear();

    public int Contar => _items.Count;

    /// <summary>
    /// Método genérico reutilizable con distintos tipos (movimientos, categorías, etc.).
    /// </summary>
    public static IEnumerable<TItem> Filtrar<TItem>(IEnumerable<TItem> origen, Func<TItem, bool> predicado)
        where TItem : class
    {
        ArgumentNullException.ThrowIfNull(origen);
        ArgumentNullException.ThrowIfNull(predicado);
        return origen.Where(predicado);
    }
}

using MoneyTrackApp.Interfaces;

namespace MoneyTrackApp.Models;

/// 
/// Clase abstracta base para categorías
/// 
public abstract class CategoriaBase : IValidable
{
    private int _idCategoria;
    private string _nombre = string.Empty;
    private string _tipo = string.Empty;
    private string? _descripcion;
    private bool _activa = true;

    public int IdCategoria
    {
        get => _idCategoria;
        set => _idCategoria = value;
    }

    public string Nombre
    {
        get => _nombre;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("El nombre de la categoría no puede estar vacío.", nameof(Nombre));
            _nombre = value.Trim();
        }
    }

    public string Tipo
    {
        get => _tipo;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("El tipo de categoría no puede estar vacío.", nameof(Tipo));
            _tipo = value.Trim();
        }
    }

    public string? Descripcion
    {
        get => _descripcion;
        set => _descripcion = value?.Trim();
    }

    public bool Activa
    {
        get => _activa;
        set => _activa = value;
    }

    public virtual bool Validar()
    {
        return !string.IsNullOrWhiteSpace(_nombre) && !string.IsNullOrWhiteSpace(_tipo);
    }
}

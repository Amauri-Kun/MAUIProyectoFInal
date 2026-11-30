using MoneyTrackApp.Interfaces;

namespace MoneyTrackApp.Models;

/// <summary>
/// Movimiento de tipo ahorro (clase hermana de Gasto e Ingreso).
/// Representa dinero apartado hacia una meta.
/// </summary>
public class Ahorro : MovimientoBase, IResumenFinanciero
{
    private string _metaDestino = "Ahorro general";

    public string MetaDestino
    {
        get => _metaDestino;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La meta de ahorro no puede estar vacía.", nameof(MetaDestino));
            _metaDestino = value.Trim();
        }
    }

    public override string ObtenerTipo() => "Ahorro";

    public override bool Validar()
    {
        return base.Validar() && !string.IsNullOrWhiteSpace(_metaDestino);
    }

    public decimal CalcularPorcentajeMeta(decimal objetivo)
    {
        if (objetivo <= 0) return 0;
        return Math.Round((Monto / objetivo) * 100, 2);
    }

    public string GenerarResumen()
    {
        return $"Ahorro para {MetaDestino}: {Descripcion ?? "Sin descripción"} — ${Monto:N2}";
    }
}

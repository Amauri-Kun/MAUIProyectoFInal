using MoneyTrackApp.Interfaces;

namespace MoneyTrackApp.Models;

public class Gasto : MovimientoBase, IResumenFinanciero
{
    private bool _esRecurrente;

    public bool EsRecurrente
    {
        get => _esRecurrente;
        set => _esRecurrente = value;
    }

    public override string ObtenerTipo() => "Gasto";

    public string GenerarResumen()
    {
        var recurrente = EsRecurrente ? "recurrente" : "único";
        return $"Gasto {recurrente}: {Descripcion ?? "Sin descripción"} — ${Monto:N2}";
    }
}
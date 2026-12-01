namespace MoneyTrackApp.Dtos;

public class ProyeccionAnual
{
    public int Anio { get; set; }
    public decimal PatrimonioFinAnio { get; set; }
    public decimal IngresosAnio { get; set; }
    public decimal GastosAnio { get; set; }
}

public class EscenarioPrediccionResultado
{
    public string Nombre { get; set; } = string.Empty;
    public decimal PatrimonioFinal { get; set; }
    public int? MesQuiebre { get; set; }
    public List<ProyeccionAnual> ProyeccionAnual { get; set; } = new();
    public decimal GastoCategoriaMayor5Anios { get; set; }
    public string NombreCategoriaMayor { get; set; } = string.Empty;
    public string ResumenCorto { get; set; } = string.Empty;

    public string PatrimonioFormateado => $"${PatrimonioFinal:N0}";
    public string QuiebreTexto =>
        MesQuiebre is null
            ? "Sin déficit proyectado en 5 años"
            : $"Déficit proyectado en mes {MesQuiebre} (año {(MesQuiebre - 1) / 12 + 1})";
}

public class PrediccionResultado
{
    public EscenarioPrediccionResultado Pesimista { get; set; } = new();
    public EscenarioPrediccionResultado Realista { get; set; } = new();
    public EscenarioPrediccionResultado Optimista { get; set; } = new();
    public string ResumenGeneral { get; set; } = string.Empty;
    public string ImpactoCategoriaTexto { get; set; } = string.Empty;
    public string? AlertaQuiebre { get; set; }

    public IEnumerable<EscenarioPrediccionResultado> Todos =>
        [Pesimista, Realista, Optimista];
}

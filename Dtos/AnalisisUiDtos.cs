namespace MoneyTrackApp.Dtos;

public class GastoCategoriaUiItem
{
    public string Nombre { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public double Porcentaje { get; set; }
    public string ColorHex { get; set; } = "#046C4E";
    public string TotalFormateado => $"${Total:N2}";
    public string PorcentajeTexto => $"{Porcentaje * 100:0.#}%";
}

public class AlertaPresupuestoItem
{
    public string NombreCategoria { get; set; } = string.Empty;
    public decimal Gastado { get; set; }
    public decimal Limite { get; set; }
    public double PorcentajeUsado { get; set; }
    public string Mensaje =>
        $"{NombreCategoria} alcanzó el {PorcentajeUsado * 100:0.#}% de su presupuesto (${Gastado:N2} / ${Limite:N2}).";
}

public enum PeriodoAnalisis
{
    EsteMes,
    TresMeses,
    Anio
}

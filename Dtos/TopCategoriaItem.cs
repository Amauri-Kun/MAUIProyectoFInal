namespace MoneyTrackApp.Dtos;

public class TopCategoriaItem
{
    public string Nombre { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public double Porcentaje { get; set; }
    public string ColorHex { get; set; } = "#046C4E";
    public string TotalFormateado => $"${Total:N2}";
    public string PorcentajeTexto => $"{Porcentaje * 100:0.#}%";
}

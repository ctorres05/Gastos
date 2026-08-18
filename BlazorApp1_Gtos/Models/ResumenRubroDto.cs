namespace BlazorApp1_Gtos.Models;

public class ResumenRubroDto
{
    public int? RubroId { get; set; }
    public string RubroNombre { get; set; } = string.Empty;
    public decimal IngresosPresupuestados { get; set; }
    public decimal IngresosReales { get; set; }
    public decimal EgresosPresupuestados { get; set; }
    public decimal EgresosReales { get; set; }

    public decimal BalancePresupuestado => IngresosPresupuestados - EgresosPresupuestados;
    public decimal BalanceReal => IngresosReales - EgresosReales;
}

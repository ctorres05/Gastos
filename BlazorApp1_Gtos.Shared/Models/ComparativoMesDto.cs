namespace BlazorApp1_Gtos.Models;

public class ComparativoMesDto
{
    public int Mes { get; set; }
    public string NombreMes { get; set; } = "";
    public decimal IngresosPresupuestados { get; set; }
    public decimal IngresosReales { get; set; }
    public decimal EgresosPresupuestados { get; set; }
    public decimal EgresosReales { get; set; }
    public decimal BalancePresupuestado => IngresosPresupuestados - EgresosPresupuestados;
    public decimal BalanceReal => IngresosReales - EgresosReales;
    public bool TieneDatos { get; set; }
}

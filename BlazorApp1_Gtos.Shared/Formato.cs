using System.Globalization;

namespace BlazorApp1_Gtos.Components.Shared;

/// <summary>
/// Formatos de montos, meses y fechas usados en toda la interfaz.
/// Se fija la cultura es-AR para que el resultado no dependa de la configuración del servidor.
/// </summary>
public static class Formato
{
    public static readonly CultureInfo Ar = new("es-AR");

    /// <summary>"$ 1.234.567" (sin decimales).</summary>
    public static string Pesos(decimal valor) => "$ " + valor.ToString("N0", Ar);

    /// <summary>"$ 1.234,50" (con decimales).</summary>
    public static string PesosConCentavos(decimal valor) => "$ " + valor.ToString("N2", Ar);

    /// <summary>"+$ 1.000" o "−$ 1.000".</summary>
    public static string PesosConSigno(decimal valor) => (valor < 0 ? "−" : "+") + Pesos(Math.Abs(valor));

    /// <summary>Solo lleva signo si es negativo: "$ 1.000" o "−$ 1.000".</summary>
    public static string PesosNegativo(decimal valor) => (valor < 0 ? "−" : "") + Pesos(Math.Abs(valor));

    /// <summary>"Noviembre".</summary>
    public static string NombreMes(int mes) => Capitalizar(new DateTime(2000, mes, 1).ToString("MMMM", Ar));

    /// <summary>"Nov".</summary>
    public static string MesCorto(int mes) => Capitalizar(new DateTime(2000, mes, 1).ToString("MMM", Ar).TrimEnd('.'));

    /// <summary>"Noviembre 2026".</summary>
    public static string Periodo(int mes, int anio) => $"{NombreMes(mes)} {anio}";

    /// <summary>"16/11/2026".</summary>
    public static string Fecha(DateTime fecha) => fecha.ToString("dd/MM/yyyy", Ar);

    /// <summary>"16 de noviembre".</summary>
    public static string FechaLarga(DateTime fecha) => fecha.ToString("d 'de' MMMM", Ar);

    /// <summary>"Hoy", "Ayer" o "16 de noviembre".</summary>
    public static string DiaCorto(DateTime fecha)
    {
        var hoy = DateTime.Today;
        if (fecha.Date == hoy) return "Hoy";
        if (fecha.Date == hoy.AddDays(-1)) return "Ayer";
        return FechaLarga(fecha);
    }

    public static string Porcentaje(decimal valor) => valor.ToString("0", Ar) + " %";

    public static string Capitalizar(string texto) =>
        string.IsNullOrEmpty(texto) ? texto : char.ToUpper(texto[0], Ar) + texto[1..];
}

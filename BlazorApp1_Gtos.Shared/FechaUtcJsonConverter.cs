using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazorApp1_Gtos.Components.Shared;

/// <summary>
/// Cómo viajan las fechas entre la API y el navegador: siempre en UTC ("2026-12-04T00:00:00Z") y,
/// al leerlas, se quedan en UTC (Kind=Utc) sin pasarlas a la hora local.
///
/// Por qué: las fechas de los gastos se guardan como medianoche UTC del día elegido. Npgsql (con el
/// comportamiento legacy) las devuelve en la hora local del servidor, y el JSON por defecto las mandaba
/// con zona horaria ("2026-12-03T21:00:00-03:00"). El navegador las pasaba a su hora local y el 4/12
/// se mostraba (y al editar, se guardaba) como 3/12.
///
/// Para mostrar un instante en hora local (fecha de alta, de creación) se usa .ToLocalTime().
/// Se registra en el servidor (Program.cs) y en el cliente (ApiBase.Json).
/// </summary>
public sealed class FechaUtcJsonConverter : JsonConverter<DateTime>
{
    private const string FormatoUtc = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var texto = reader.GetString() ?? throw new JsonException("Fecha vacía.");

        // Con zona ("Z", "-03:00"): se pasa a UTC. Sin zona: se toma como UTC.
        var valor = DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out var conZona)
            ? conZona.UtcDateTime
            : throw new JsonException($"Fecha no válida: {texto}");

        return DateTime.SpecifyKind(valor, DateTimeKind.Utc);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        // Las fechas en hora local se pasan a UTC; las que no indican zona se consideran UTC.
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
        writer.WriteStringValue(utc.ToString(FormatoUtc, CultureInfo.InvariantCulture));
    }
}

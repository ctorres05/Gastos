using Npgsql;

namespace BlazorApp1_Gtos.Data;

/// <summary>
/// La conexión a PostgreSQL puede venir en dos formatos:
/// - el de Npgsql: "Host=...;Database=...;Username=...;Password=...;SSL Mode=Require"
/// - la dirección que da Neon: "postgresql://usuario:clave@host/base?sslmode=require"
/// Npgsql solo entiende el primero, así que la dirección se convierte antes de usarla.
/// </summary>
public static class CadenaConexion
{
    public static string Normalizar(string cadena)
    {
        cadena = cadena.Trim();
        if (!cadena.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !cadena.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return cadena;
        }

        var uri = new Uri(cadena);
        // La clave puede tener ":" o caracteres codificados (%40 es "@"): se separa en el primer ":".
        var usuarioYClave = uri.UserInfo.Split(':', 2);

        var resultado = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(usuarioYClave[0]),
            Password = usuarioYClave.Length > 1 ? Uri.UnescapeDataString(usuarioYClave[1]) : null,
            SslMode = SslMode.Prefer
        };

        // De los parámetros de la dirección solo importa sslmode; los demás
        // (por ejemplo channel_binding) se ignoran.
        foreach (var parte in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var claveValor = parte.Split('=', 2);
            if (claveValor.Length == 2 && claveValor[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            {
                resultado.SslMode = claveValor[1].ToLowerInvariant() switch
                {
                    "disable" => SslMode.Disable,
                    "allow" => SslMode.Allow,
                    "prefer" => SslMode.Prefer,
                    "verify-ca" => SslMode.VerifyCA,
                    "verify-full" => SslMode.VerifyFull,
                    _ => SslMode.Require
                };
            }
        }

        return resultado.ConnectionString;
    }
}

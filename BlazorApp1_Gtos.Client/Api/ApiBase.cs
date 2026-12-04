using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;

namespace BlazorApp1_Gtos.Client.Api;

/// <summary>
/// Base de los clientes de la API. Hace las llamadas HTTP y traduce las respuestas
/// para que las pantallas sigan trabajando igual que cuando llamaban a los servicios:
/// - 400: lanza InvalidOperationException con el mensaje del servidor.
/// - 401: la sesión venció; recarga en /login.
/// - otro error: lanza HttpRequestException con el mensaje del servidor.
/// </summary>
public abstract class ApiBase(HttpClient http, NavigationManager nav)
{
    // Igual que en el servidor (Program.cs): las entidades tienen referencias circulares,
    // y las fechas viajan en UTC sin pasarse a la hora local (ver FechaUtcJsonConverter).
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        Converters = { new BlazorApp1_Gtos.Components.Shared.FechaUtcJsonConverter() }
    };

    protected async Task<T> GetAsync<T>(string url) =>
        await LeerAsync<T>(await http.GetAsync(url));

    protected async Task<T> PostAsync<T>(string url, object? cuerpo = null) =>
        await LeerAsync<T>(await http.PostAsJsonAsync(url, cuerpo, Json));

    protected async Task PostAsync(string url, object? cuerpo = null) =>
        await VerificarAsync(await http.PostAsJsonAsync(url, cuerpo, Json));

    protected async Task PutAsync(string url, object cuerpo) =>
        await VerificarAsync(await http.PutAsJsonAsync(url, cuerpo, Json));

    protected async Task<T> DeleteAsync<T>(string url) =>
        await LeerAsync<T>(await http.DeleteAsync(url));

    protected async Task DeleteAsync(string url) =>
        await VerificarAsync(await http.DeleteAsync(url));

    /// <summary>Arma un parámetro de query escapado ("nombre=valor"), o vacío si el valor es null.</summary>
    protected static string Q(string nombre, object? valor) =>
        valor is null ? "" : $"{nombre}={Uri.EscapeDataString(Convert.ToString(valor, System.Globalization.CultureInfo.InvariantCulture)!)}";

    /// <summary>Une los parámetros no vacíos en una query string ("?a=1&b=2").</summary>
    protected static string Query(params string[] partes)
    {
        var validas = partes.Where(p => p.Length > 0).ToArray();
        return validas.Length == 0 ? "" : "?" + string.Join("&", validas);
    }

    private async Task<T> LeerAsync<T>(HttpResponseMessage respuesta)
    {
        await VerificarAsync(respuesta);

        // Results.Ok(null) llega como cuerpo vacío: significa "no encontrado" (null).
        var texto = await respuesta.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(texto))
            return default!;
        return JsonSerializer.Deserialize<T>(texto, Json)!;
    }

    private async Task VerificarAsync(HttpResponseMessage respuesta)
    {
        if (respuesta.IsSuccessStatusCode) return;

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Sesión vencida o cookie borrada: volver a ingresar y regresar a esta pantalla.
            var volver = Uri.EscapeDataString(nav.ToBaseRelativePath(nav.Uri));
            nav.NavigateTo($"/login?returnUrl=%2F{volver}", forceLoad: true);
            throw new InvalidOperationException("La sesión venció. Volvé a ingresar.");
        }

        var mensaje = await respuesta.Content.ReadAsStringAsync();
        if (respuesta.StatusCode == HttpStatusCode.BadRequest)
            throw new InvalidOperationException(mensaje);

        throw new HttpRequestException(
            string.IsNullOrWhiteSpace(mensaje) ? $"Error del servidor ({(int)respuesta.StatusCode})." : mensaje,
            null, respuesta.StatusCode);
    }
}

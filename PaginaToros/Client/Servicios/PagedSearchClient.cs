using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Net.Http.Json;
using System.Text;

namespace PaginaToros.Client.Servicios
{
    /// <summary>Llamada común a los endpoints SearchPaged (página + total + orden en el servidor).</summary>
    public static class PagedSearchClient
    {
        public static async Task<Respuesta<PagedResponse<T>>> GetPageAsync<T>(
            this HttpClient http,
            string endpoint,
            int skip,
            int take,
            string? filtro,
            string? sortBy,
            bool sortDescending)
        {
            var url = new StringBuilder($"{endpoint}?skip={skip}&take={take}");
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                url.Append("&expression=").Append(Uri.EscapeDataString(filtro));
            }

            if (!string.IsNullOrWhiteSpace(sortBy))
            {
                url.Append("&sortBy=").Append(Uri.EscapeDataString(sortBy))
                   .Append("&sortDescending=").Append(sortDescending ? "true" : "false");
            }

            var result = await http.GetFromJsonAsync<Respuesta<PagedResponse<T>>>(url.ToString());
            return result ?? new Respuesta<PagedResponse<T>> { Exito = 0, Mensaje = "Sin respuesta", List = new PagedResponse<T>() };
        }
    }
}

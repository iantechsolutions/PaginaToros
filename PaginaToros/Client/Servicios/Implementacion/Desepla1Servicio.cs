using PaginaToros.Client.Servicios.Contrato;
using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Net.Http.Json;
using PaginaToros.Client.Servicios;

namespace PaginaToros.Client.Servicios.Implementacion
{
    public class Desepla1Servicio : IDesepla1Servicio
    {
        private readonly HttpClient _http;
        public Desepla1Servicio(HttpClient http)
        {
            _http = http;
        }
        public async Task<Respuesta<List<Desepla1DTO>>> Lista(int skip, int take)
        {
            var result = await _http.GetFromJsonAsync<Respuesta<List<Desepla1DTO>>>($"api/Desepla1/lista?skip={skip}&take={take}");
            return result!;
        }

        public async Task<Respuesta<int>> CantidadTotal()
        {
            var result = await _http.GetFromJsonAsync<Respuesta<int>>($"api/Desepla1/cantidad");
            return result;
        }
        public async Task<Respuesta<List<Desepla1DTO>>> LimitadosFiltrados(int skip, int take, string? filter = null)
        {
            var result = await _http.GetFromJsonAsync<Respuesta<List<Desepla1DTO>>>($"api/Desepla1/LimitadosFiltrados?skip={skip}&take={take}&expression={filter}");
            return result;
        }
        public Task<Respuesta<PagedResponse<Desepla1DTO>>> SearchPaged(int skip, int take, string? filtro, string? sortBy, bool sortDescending)
            => _http.GetPageAsync<Desepla1DTO>("api/Desepla1/SearchPaged", skip, take, filtro, sortBy, sortDescending);

        public async Task<Respuesta<List<Desepla1DTO>>> LimitadosFiltradosNoInclude(int skip, int take, string? filter = null)
        {
            var result = await _http.GetFromJsonAsync<Respuesta<List<Desepla1DTO>>>($"api/Desepla1/LimitadosFiltradosNoInclude?skip={skip}&take={take}&expression={filter}");
            return result;
        }

        public async Task<Respuesta<List<Desepla1DTO>>> GetBySocioId(int socioId)
        {
            string filter = $"Socio.Id={socioId}";
            var result = await _http.GetFromJsonAsync<Respuesta<List<Desepla1DTO>>>($"api/Desepla1/LimitadosFiltrados?skip=0&take=0&expression={filter}");
            return result;
        }


        public async Task<bool> Eliminar(int id)
        {
            var result = await _http.DeleteAsync($"api/Desepla1/Eliminar/{id}");
            var response = await result.Content.ReadFromJsonAsync<Respuesta<string>>();
            return response!.Exito == 1;
        }

        public async Task<Respuesta<Desepla1DTO>> Crear(Desepla1DTO entidad)
        {
            var result = await _http.PostAsJsonAsync("api/Desepla1/Guardar", entidad);
            var response = await result.Content.ReadFromJsonAsync<Respuesta<Desepla1DTO>>();
            return response!;
        }

        public async Task<bool> Editar(Desepla1DTO entidad)
        {
            var result = await _http.PutAsJsonAsync("api/Desepla1/Editar", entidad);
            var response = await result.Content.ReadFromJsonAsync<Respuesta<Desepla1DTO>>();

            return response!.Exito == 1;
        }

        public async Task<Respuesta<Desepla1DTO>> Filtrar(string descripcion)
        {
            var result = await _http.GetFromJsonAsync<Respuesta<Desepla1DTO>>($"api/Desepla1/filtrar?categoriaItem={descripcion}");
            return result!;
        }

        public async Task<Respuesta<int>> RecalcularPeriodosCabecera()
        {
            var result = await _http.PostAsync("api/Desepla1/RecalcularPeriodosCabecera", null);
            var response = await result.Content.ReadFromJsonAsync<Respuesta<int>>();
            return response!;
        }

        public async Task<Respuesta<Desepla1PlantelAmbiguityRepairResult>> RepairAmbiguousPlantels()
        {
            var result = await _http.PostAsync("api/Desepla1/RepairAmbiguousPlantels", null);
            var response = await result.Content.ReadFromJsonAsync<Respuesta<Desepla1PlantelAmbiguityRepairResult>>();
            return response!;
        }
    }
}

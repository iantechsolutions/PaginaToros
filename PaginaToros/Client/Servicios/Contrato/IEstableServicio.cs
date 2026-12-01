using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;

namespace PaginaToros.Client.Servicios.Contrato
{
    public interface IEstableServicio
    {
        Task<Respuesta<List<EstableDTO>>> Lista(int page, int count);
        Task<Respuesta<int>> CantidadTotal();
        Task<Respuesta<List<EstableDTO>>> LimitadosFiltrados(int skip, int take, string filtro = null);
        Task<Respuesta<List<EstableDTO>>> LimitadosFiltradosNoInclude(int skip, int take, string filtro = null);
        Task<Respuesta<List<EstableDTO>>> GetBySocioId(int socioId);
        Task<Respuesta<PagedResponse<EstableDTO>>> SearchPaged(int skip, int take, string? filtro, string? sortBy, bool sortDescending);
        Task<Respuesta<List<TorosFilterOptionDTO>>> Search(string? term = null, int? socioId = null, IEnumerable<int>? socioIds = null, int take = 20);
        Task<bool> Eliminar(int id);
        Task<Respuesta<EstableDTO>> Crear(EstableDTO entidad);
        Task<bool> Editar(EstableDTO entidad);
        Task<Respuesta<EstableDTO>> Filtrar(string descripcion);
    }
}

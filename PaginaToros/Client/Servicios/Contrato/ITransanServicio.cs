using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;

namespace PaginaToros.Client.Servicios.Contrato
{
    public interface ITransanServicio
    {
        Task<Respuesta<List<TransanDTO>>> Lista(int page, int count);
        Task<Respuesta<int>> CantidadTotal();
        Task<Respuesta<List<TransanDTO>>> LimitadosFiltrados(int skip, int take, string filtro = null);
        Task<Respuesta<PagedResponse<TransanDTO>>> SearchPaged(int skip, int take, string? filtro, string? sortBy, bool sortDescending);
        Task<Respuesta<List<TransanDTO>>> GetBySocioCod(string socioCod);
        Task<Respuesta<List<TransanTransferAudit>>> Auditoria(int transanId);
        Task<bool> Eliminar(int id);
        Task<Respuesta<TransanDTO>> Crear(TransanSaveRequestDTO entidad);
        Task<Respuesta<TransanDTO>> Editar(TransanSaveRequestDTO entidad);
        Task<Respuesta<TransanDTO>> Filtrar(string descripcion);
    }
}

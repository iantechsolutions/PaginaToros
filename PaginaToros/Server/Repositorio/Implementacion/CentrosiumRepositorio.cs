using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class CentrosiumRepositorio : ICentrosiumRepositorio
    {
        private readonly hereford_prContext _dbContext;

        public CentrosiumRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Centrosium>> Lista(int skip, int take)
        {

            try
            {

                // Use Skip and Take for paging, and include Socio
                return await _dbContext.Centrosia
                                                 .OrderByDescending(t => t.Id)
                                                 .Skip(skip)
                                                 .Take(take)
                                                 .ToListAsync();
            }
            catch
            {
                throw;
            }
        }


        public async Task<Centrosium> Obtener(Expression<Func<Centrosium, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Centrosia.Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }
        // Campos ordenables del listado (SearchPaged): coinciden con la Property de las columnas de
        // Client/Pages/CentrosIa/Centros.razor. FCH_USU no se completa al dar de alta un centro,
        // así que por defecto va el último cargado (id).
        public const string SortOrdenCarga = "Id";

        public static readonly SortMap<Centrosium> Orden = new SortMap<Centrosium>(x => x.Id, SortOrdenCarga, defaultDescending: true)
            .AddId(SortOrdenCarga)
            .AddNumericText(nameof(Centrosium.Nrocen), x => x.Nrocen)
            .Add(nameof(Centrosium.Nombre), x => x.Nombre)
            .AddNumericText(nameof(Centrosium.NroCSayg), x => x.NroCSayg);

        public Task<(List<Centrosium> Items, int TotalCount)> SearchPagedAsync(int skip, int take, string? filtro, string? sortBy, bool sortDescending)
        {
            IQueryable<Centrosium> query = _dbContext.Centrosia.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            return query.ToSortedPageAsync(Orden, skip, take, sortBy, sortDescending);
        }

        public async Task<List<Centrosium>> LimitadosFiltrados(int skip, int take, string filtro = null)
        {
            try
            {
                List<Centrosium> a;
                if (filtro is not null) { 
                    a = await _dbContext.Centrosia.Where(filtro).Skip(skip).ToListAsync();
                }
                else
                {
                    a = await _dbContext.Centrosia.Skip(skip).ToListAsync();
                }
                if (take == 0)
                {
                    return a.OrderByDescending(t => t.Id).ToList();
                }
                else
                {
                    return a.Take(take).OrderByDescending(t => t.Id).ToList();
                }
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Eliminar(Centrosium entidad)
        {
            try
            {
                _dbContext.Centrosia.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Centrosium> Crear(Centrosium entidad)
        {
            try
            {
                _dbContext.Set<Centrosium>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Centrosium entidad)
        {
            try
            {
                _dbContext.Update(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }
        public async Task<IQueryable<Centrosium>> Consultar(Expression<Func<Centrosium, bool>> filtro = null)
        {
            IQueryable<Centrosium> queryEntidad = filtro == null
                    ? _dbContext.Centrosia.Take(30)  // Apply Take(30) before filtering
                    : _dbContext.Centrosia.Where(filtro);

            return queryEntidad;
        }

        public async Task<int> CantidadTotal()
        {
            try
            {
                return _dbContext.Centrosia.Count();
            }
            catch
            {
                throw;
            }
        }
    }
}

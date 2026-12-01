using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class EstableRepositorio : IEstableRepositorio
    {
        private readonly hereford_prContext _dbContext;

        public EstableRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Estable>> Lista(int skip, int take)
        {
            var baseQuery = _dbContext.Estables
                .AsNoTracking()
                .OrderByDescending(e => e.Id);

            var pageIds = await baseQuery
                .Select(e => e.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

            var result = await _dbContext.Estables
                .AsNoTracking()
                .Where(e => pageIds.Contains(e.Id))
                .Include(e => e.Socio)
                .Include(e => e.Provincia)
                .ToListAsync();

            return result
                .GroupBy(e => e.Id)
                .Select(g => g.First())
                .OrderByDescending(e => e.Id) 
                .ToList();
        }


        public async Task<Estable> Obtener(Expression<Func<Estable, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Estables.Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }
        // Campos ordenables del listado (SearchPaged): coinciden con la Property de las columnas de
        // Client/Pages/Establecimientos/Establecimientos.razor. No hay fecha de alta confiable
        // (FCH_USU es legacy y FECING copia la del socio), así que por defecto va el último cargado.
        public const string SortOrdenCarga = "Id";

        public static readonly SortMap<Estable> Orden = new SortMap<Estable>(x => x.Id, SortOrdenCarga, defaultDescending: true)
            .AddId(SortOrdenCarga)
            .AddNumericText(nameof(Estable.Ecod), x => x.Ecod)
            .Add("Socio.Nombre", x => x.Socio!.Nombre)
            .Add(nameof(Estable.Activo), x => x.Activo)
            .Add(nameof(Estable.Nombre), x => x.Nombre)
            .Add(nameof(Estable.Encargado), x => x.Encargado)
            .Add(nameof(Estable.Direcc), x => x.Direcc)
            .Add(nameof(Estable.Tel), x => x.Tel)
            .Add(nameof(Estable.Locali), x => x.Locali)
            .Add(nameof(Estable.Codpos), x => x.Codpos)
            .Add("Provincia.Nombre", x => x.Provincia!.Nombre)
            .Add(nameof(Estable.Codzon), x => x.Codzon)
            .Add(nameof(Estable.Fechacreacion), x => x.Fechacreacion);

        public Task<(List<Estable> Items, int TotalCount)> SearchPagedAsync(int skip, int take, string? filtro, string? sortBy, bool sortDescending)
        {
            IQueryable<Estable> query = _dbContext.Estables
                .AsNoTracking()
                .Include(x => x.Socio)
                .Include(x => x.Provincia);

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            return query.ToSortedPageAsync(Orden, skip, take, sortBy, sortDescending);
        }

        public async Task<List<Estable>> LimitadosFiltrados(int skip, int take, string filtro = null)
        {
            try
            {
                List<Estable> a;
                if (filtro is not null)
                {
                    a = await _dbContext.Estables.Include(t => t.Socio).Include(x => x.Provincia).Where(filtro).Skip(skip).ToListAsync();
                }
                else
                {
                    a = await _dbContext.Estables.Include(t=>t.Socio).Include(x => x.Provincia).Skip(skip).ToListAsync();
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

        public async Task<List<Estable>> LimitadosFiltradosNoInclude(int skip, int take, string filtro = null)
        {
            try
            {
                List<Estable> a;
                if (filtro is not null)
                {
                    a = await _dbContext.Estables.Where(filtro).Skip(skip).ToListAsync();
                }
                else
                {
                    a = await _dbContext.Estables.Skip(skip).ToListAsync();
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

        public async Task<bool> Eliminar(Estable entidad)
        {
            try
            {
                _dbContext.Estables.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Estable> Crear(Estable entidad)
        {
            try
            {
                _dbContext.Set<Estable>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Estable entidad)
        {
            try
            {
                var estableviejo = _dbContext.Estables.Where(x=>x.Id == entidad.Id).First();
                try
                {
                    if(estableviejo.Ecod!= entidad.Ecod)
                    {
                        var solicis = _dbContext.Solici1s.Where(x => x.Codest == estableviejo.Ecod).ToList();
                        foreach(var soli in solicis)
                        {
                            soli.Codest = entidad.Ecod;
                            _dbContext.Update(soli);
                        }
                        var transsbs = _dbContext.Transsbs.Where(x => x.Ecod == estableviejo.Ecod).ToList();
                        foreach(var tran in transsbs)
                        {
                            tran.Ecod = entidad.Ecod;
                            _dbContext.Update(tran);
                        }
                        var resins = _dbContext.Resin1s.Where(x => x.Estcod == estableviejo.Ecod).ToList();
                        foreach(var resi in resins)
                        {
                            resi.Estcod = entidad.Ecod;
                            _dbContext.Update(resi);
                        }
                    }
                    _dbContext.Update(entidad);
                    await _dbContext.SaveChangesAsync();
                    return true;
                }
                catch {
                    throw;
                }
                
            }
            catch
            {
                throw;
            }
        }
        public async Task<IQueryable<Estable>> Consultar(Expression<Func<Estable, bool>> filtro = null)
        {
            IQueryable<Estable> queryEntidad = filtro == null
                    ? _dbContext.Estables.Take(30)  // Apply Take(30) before filtering
                    : _dbContext.Estables.Where(filtro);

            return queryEntidad;
        }

        public async Task<int> CantidadTotal()
        {
            try
            {
                return _dbContext.Estables.Count();
            }
            catch
            {
                throw;
            }
        }
    }
}

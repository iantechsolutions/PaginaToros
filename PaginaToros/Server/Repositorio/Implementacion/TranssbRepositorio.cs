using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class TranssbRepositorio : ITranssbRepositorio
    {
        private readonly hereford_prContext _dbContext;

        public TranssbRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Transsb>> Lista(int skip, int take)
        {

            try
            {

                // Use Skip and Take for paging, and include Socio
                return await _dbContext.Transsbs.Include(x=>x.Establecimiento)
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


        public async Task<Transsb> Obtener(Expression<Func<Transsb, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Transsbs.Include(x => x.Establecimiento).Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }
        // Campos ordenables del listado (SearchPaged): coinciden con la Property de las columnas de
        // Client/Pages/Transferencias/Toros/TransferenciasSb.razor. Por defecto, la fecha de
        // transferencia más reciente primero (FECTRANS siempre está cargada). Los datos del toro
        // (HBA, tatuaje, nombre) no son columnas de TRANSSB: no se ordena por ellos.
        public static readonly SortMap<Transsb> Orden = new SortMap<Transsb>(x => x.Id, nameof(Transsb.Fectrans), defaultDescending: true)
            .Add(nameof(Transsb.Fectrans), x => x.Fectrans)
            .AddId(nameof(Transsb.Id))
            .AddNumericText(nameof(Transsb.NroTrans), x => x.NroTrans)
            .Add(nameof(Transsb.NroOrden), x => x.NroOrden)
            .Add(nameof(Transsb.Vnom), x => x.Vnom)
            .Add(nameof(Transsb.Cnom), x => x.Cnom)
            .Add("Establecimiento.Nombre", x => x.Establecimiento!.Nombre);

        public Task<(List<Transsb> Items, int TotalCount)> SearchPagedAsync(int skip, int take, string? filtro, string? sortBy, bool sortDescending)
        {
            IQueryable<Transsb> query = _dbContext.Transsbs
                .AsNoTracking()
                .Include(t => t.Establecimiento);

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            return query.ToSortedPageAsync(Orden, skip, take, sortBy, sortDescending);
        }

        public async Task<List<Transsb>> LimitadosFiltrados(int skip, int take, string? expression = null)
        {
            IQueryable<Transsb> q = _dbContext.Transsbs
                .AsNoTracking()
                .Include(t => t.Establecimiento); 
                                                  

            if (!string.IsNullOrWhiteSpace(expression))
            {
                q = q.Where(expression);
            }

            if (take > 0)
            {
                q = q.OrderByDescending(x => x.Id).Skip(skip).Take(take);
            }

            return await q.ToListAsync();
        }


        public async Task<List<Transsb>> LimitadosFiltradosNoInclude(int skip, int take, string filtro = null)
        {
            try
            {
                List<Transsb> a;
                if (filtro is not null)
                {
                    a = await _dbContext.Transsbs.Where(filtro).Skip(skip).ToListAsync();
                }
                else
                {
                    a = await _dbContext.Transsbs.Skip(skip).ToListAsync();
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

        public async Task<bool> Eliminar(Transsb entidad)
        {
            try
            {
                _dbContext.Transsbs.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Transsb> Crear(Transsb entidad)
        {
            try
            {
                _dbContext.Set<Transsb>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Transsb entidad)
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
        public async Task<IQueryable<Transsb>> Consultar(Expression<Func<Transsb, bool>> filtro = null)
        {
            IQueryable<Transsb> queryEntidad = filtro == null
                    ? _dbContext.Transsbs.Take(30)  // Apply Take(30) before filtering
                    : _dbContext.Transsbs.Where(filtro);

            return queryEntidad;
        }

        public async Task<int> CantidadTotal()
        {
            try
            {
                return _dbContext.Transsbs.Count();
            }
            catch
            {
                throw;
            }
        }
    }
}

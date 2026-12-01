using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class FutcontrolRepositorio : IFutcontrolRepositorio
    {
        private readonly hereford_prContext _dbContext;

        public FutcontrolRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Futcontrol>> Lista(int skip, int take)
        {

            try
            {
                return await ApplyCreationOrder(_dbContext.Futcontrols)
                    .Skip(skip)
                    .Take(take)
                    .ToListAsync();
            }
            catch
            {
                throw;
            }
        }


        public async Task<Futcontrol> Obtener(Expression<Func<Futcontrol, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Futcontrols.Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }
        public async Task<List<Futcontrol>> LimitadosFiltrados(int skip, int take, string filtro = null)
        {
            try
            {
                IQueryable<Futcontrol> query = _dbContext.Futcontrols;

                if (!string.IsNullOrWhiteSpace(filtro))
                {
                    query = query.Where(filtro);
                }

                query = ApplyCreationOrder(query)
                    .Skip(skip);

                if (take > 0)
                {
                    query = query.Take(take);
                }

                return await query.ToListAsync();
            }
            catch
            {
                throw;
            }
        }

        // Campos ordenables del listado (SearchPaged): coinciden con la Property de las columnas de
        // Client/Pages/Transferencias/Futuro/TransferenciasFu.razor. Por defecto, la fecha de
        // transferencia más reciente primero (FECTRANS siempre está cargada; FCH_USU no).
        public static readonly SortMap<Futcontrol> Orden = new SortMap<Futcontrol>(x => x.Id, nameof(Futcontrol.Fectrans), defaultDescending: true)
            .Add(nameof(Futcontrol.Fectrans), x => x.Fectrans)
            .Add(nameof(Futcontrol.FchUsu), x => x.FchUsu)
            .AddNumericText(nameof(Futcontrol.NroTrans), x => x.NroTrans)
            .Add(nameof(Futcontrol.Vnom), x => x.Vnom)
            .Add(nameof(Futcontrol.Cnom), x => x.Cnom)
            .Add(nameof(Futcontrol.Plantel), x => x.Plantel)
            .Add(nameof(Futcontrol.PlantDest), x => x.PlantDest)
            .Add(nameof(Futcontrol.CantHem), x => x.CantHem)
            .Add(nameof(Futcontrol.CantMach), x => x.CantMach)
            .Add(nameof(Futcontrol.Hemsta), x => x.Hemsta);

        public Task<(List<Futcontrol> Items, int TotalCount)> SearchPagedAsync(int skip, int take, string? filtro, string? sortBy, bool sortDescending)
        {
            IQueryable<Futcontrol> query = _dbContext.Futcontrols.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            return query.ToSortedPageAsync(Orden, skip, take, sortBy, sortDescending);
        }

        public async Task<bool> Eliminar(Futcontrol entidad)
        {
            try
            {
                _dbContext.Futcontrols.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Futcontrol> Crear(Futcontrol entidad)
        {
            try
            {
                _dbContext.Set<Futcontrol>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Futcontrol entidad)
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
        public async Task<IQueryable<Futcontrol>> Consultar(Expression<Func<Futcontrol, bool>> filtro = null)
        {
            IQueryable<Futcontrol> queryEntidad = filtro == null
                    ? _dbContext.Futcontrols.Take(30)  // Apply Take(30) before filtering
                    : _dbContext.Futcontrols.Where(filtro);

            return queryEntidad;
        }

        public async Task<int> CantidadTotal()
        {
            try
            {
                return _dbContext.Futcontrols.Count();
            }
            catch
            {
                throw;
            }
        }

        private static IOrderedQueryable<Futcontrol> ApplyCreationOrder(IQueryable<Futcontrol> query)
            => query
                .OrderByDescending(x => x.FchUsu.HasValue)
                .ThenByDescending(x => x.FchUsu)
                .ThenByDescending(x => x.Id);
    }
}

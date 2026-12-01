using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Text.Json;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class InspectRepositorio : IInspectRepositorio
    {
        private readonly hereford_prContext _dbContext;

        public InspectRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Inspect>> Lista(int skip, int take)
        {

            try
            {
                return await ApplyCreationOrder(_dbContext.Inspects.Include(x => x.Provincia))
                    .Skip(skip)
                    .Take(take)
                    .ToListAsync();
            }
            catch
            {
                throw;
            }
        }


        public async Task<Inspect> Obtener(Expression<Func<Inspect, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Inspects.Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }
        public async Task<List<Inspect>> LimitadosFiltradosIncludeZonas(int skip, int take, string filtro = null)
        {
            try
            {
                IQueryable<Inspect> query = _dbContext.Inspects
                    .AsNoTracking()
                    .Include(x => x.Provincia)
                    .Include(x => x.Zonas);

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

                var a = await query.ToListAsync();
                Console.WriteLine("INSPECTS");
                Console.WriteLine(JsonSerializer.Serialize(a));
                return a;
            }
            catch
            {
                throw;
            }
        }

        // Campos ordenables del listado (SearchPaged): coinciden con la Property de las columnas de
        // Client/Pages/Inspectores/Inspectores.razor. FCH_USU no se completa al dar de alta un
        // inspector (los nuevos quedaban al final), así que por defecto va el último cargado (id).
        public const string SortOrdenCarga = "Id";

        public static readonly SortMap<Inspect> Orden = new SortMap<Inspect>(x => x.Id, SortOrdenCarga, defaultDescending: true)
            .AddId(SortOrdenCarga)
            .AddNumericText(nameof(Inspect.Icod), x => x.Icod)
            .Add(nameof(Inspect.Nombre), x => x.Nombre)
            .Add(nameof(Inspect.Direcc), x => x.Direcc)
            .Add(nameof(Inspect.Locali), x => x.Locali)
            .Add(nameof(Inspect.Codpos), x => x.Codpos)
            .Add("Provincia.Nombre", x => x.Provincia!.Nombre)
            .Add(nameof(Inspect.Telefo), x => x.Telefo);

        public Task<(List<Inspect> Items, int TotalCount)> SearchPagedAsync(int skip, int take, string? filtro, string? sortBy, bool sortDescending)
        {
            IQueryable<Inspect> query = _dbContext.Inspects
                .AsNoTracking()
                .Include(x => x.Provincia);

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            return query.ToSortedPageAsync(Orden, skip, take, sortBy, sortDescending);
        }

        public async Task<List<Inspect>> LimitadosFiltrados(int skip, int take, string filtro = null)
        {
            try
            {
                IQueryable<Inspect> query = _dbContext.Inspects
                    .AsNoTracking()
                    .Include(x => x.Provincia);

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

        public async Task<bool> Eliminar(Inspect entidad)
        {
            try
            {
                _dbContext.Inspects.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Inspect> Crear(Inspect entidad)
        {
            try
            {
                _dbContext.Set<Inspect>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Inspect entidad)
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
        public async Task<IQueryable<Inspect>> Consultar(Expression<Func<Inspect, bool>> filtro = null)
        {
            IQueryable<Inspect> queryEntidad = filtro == null
                    ? _dbContext.Inspects.Take(30)  // Apply Take(30) before filtering
                    : _dbContext.Inspects.Where(filtro);

            return queryEntidad;
        }

        public async Task<int> CantidadTotal()
        {
            try
            {
                return _dbContext.Inspects.Count();
            }
            catch
            {
                throw;
            }
        }

        private static IOrderedQueryable<Inspect> ApplyCreationOrder(IQueryable<Inspect> query)
            => query
                .OrderByDescending(x => x.FchUsu.HasValue)
                .ThenByDescending(x => x.FchUsu)
                .ThenByDescending(x => x.Id);
    }
}

using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class Desepla1Repositorio : IDesepla1Repositorio
    {
        private readonly hereford_prContext _dbContext;

        public Desepla1Repositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Desepla1>> Lista(int skip, int take)
        {
            try
            {
                var pageKeys = await GetPagedDeclarationKeysAsync(skip, take, null);
                if (pageKeys.Count == 0)
                {
                    return new List<Desepla1>();
                }

                var items = await _dbContext.Desepla1s
                    .AsNoTracking()
                    .Include(x => x.Plantel)
                    .Include(x => x.Socio)
                    .Where(x => pageKeys.Contains(x.Nrodec))
                    .ToListAsync();

                return OrderAndDeduplicateByKeys(items, pageKeys);
            }
            catch
            {
                throw;
            }
        }



        public async Task<Desepla1> Obtener(Expression<Func<Desepla1, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Desepla1s.Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }
        public async Task<List<Desepla1>> LimitadosFiltrados(int skip, int take, string? filtro = null)
        {
            try
            {
                var pageKeys = await GetPagedDeclarationKeysAsync(skip, take, filtro);
                if (pageKeys.Count == 0)
                {
                    return new List<Desepla1>();
                }

                var query = _dbContext.Desepla1s
                    .AsNoTracking()
                    .Include(x => x.Socio)
                    .Include(x => x.Plantel)
                    .Where(x => pageKeys.Contains(x.Nrodec));

                var items = await query.ToListAsync();
                return OrderAndDeduplicateByKeys(items, pageKeys);
            }
            catch
            {
                throw;
            }
        }

        public async Task<List<Desepla1>> LimitadosFiltradosNoInclude(int skip, int take, string? filtro = null)
        {
            try
            {
                var pageKeys = await GetPagedDeclarationKeysAsync(skip, take, filtro);
                if (pageKeys.Count == 0)
                {
                    return new List<Desepla1>();
                }

                var items = await _dbContext.Desepla1s
                    .AsNoTracking()
                    .Where(x => pageKeys.Contains(x.Nrodec))
                    .ToListAsync();

                return OrderAndDeduplicateByKeys(items, pageKeys);
            }
            catch
            {
                throw;
            }
        }
        
        public async Task<bool> Eliminar(Desepla1 entidad)
        {
            try
            {
                _dbContext.Desepla1s.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Desepla1> Crear(Desepla1 entidad)
        {
            try
            {
                _dbContext.Set<Desepla1>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Desepla1 entidad)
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
        public async Task<IQueryable<Desepla1>> Consultar(Expression<Func<Desepla1, bool>> filtro = null)
        {
            IQueryable<Desepla1> queryEntidad = filtro == null
                    ? _dbContext.Desepla1s.Take(30) 
                    : _dbContext.Desepla1s.Where(filtro);

            return queryEntidad;
        }

        public async Task<int> CantidadTotal()
        {
            try
            {
                return _dbContext.Desepla1s.Count();
            }
            catch
            {
                throw;
            }
        }

        // Campos ordenables del listado (SearchPaged). Coinciden con la Property de las columnas de
        // Client/Pages/DeclaracionesServicio/Declaraciones.razor. Por defecto, el orden de siempre:
        // fecha de declaración, después fecha de carga y por último el id, más recientes primero.
        public const string SortFechaDeclaracion = "Fecdecl";

        public static readonly SortMap<Desepla1> Orden = new SortMap<Desepla1>(x => x.Id, SortFechaDeclaracion, defaultDescending: true)
            .AddCustom(SortFechaDeclaracion, (query, descending) => descending
                ? query.OrderBy(x => x.Fecdecl == null).ThenByDescending(x => x.Fecdecl)
                    .ThenBy(x => x.FchUsu == null).ThenByDescending(x => x.FchUsu)
                    .ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.Fecdecl == null).ThenBy(x => x.Fecdecl)
                    .ThenBy(x => x.FchUsu == null).ThenBy(x => x.FchUsu)
                    .ThenByDescending(x => x.Id))
            .Add(nameof(Desepla1.Desde), x => x.Desde)
            .Add(nameof(Desepla1.Hasta), x => x.Hasta)
            .Add(nameof(Desepla1.Fchrecepcion), x => x.Fchrecepcion)
            .AddNumericText(nameof(Desepla1.Nrodec), x => x.Nrodec)
            .Add(nameof(Desepla1.NrFolio), x => x.NrFolio)
            .Add(nameof(Desepla1.Nroplan), x => x.Nroplan)
            .Add("Socio.Nombre", x => x.Socio!.Nombre)
            .Add(nameof(Desepla1.Tipse), x => x.Tipse);

        /// <summary>
        /// Página del listado de declaraciones: una fila por número de declaración (la de id más alto
        /// entre las que cumplen el filtro, como mostraba el listado), con el total de declaraciones
        /// distintas y el orden aplicado en SQL a todo el conjunto antes de paginar.
        /// </summary>
        public async Task<(List<Desepla1> Items, int TotalCount)> SearchPagedAsync(
            int skip,
            int take,
            string? filtro,
            string? sortBy,
            bool sortDescending)
        {
            IQueryable<Desepla1> query = _dbContext.Desepla1s.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            // Los ids se traen primero: en MariaDB 10.3 un "id IN (SELECT MAX(id) ... GROUP BY)" como
            // subconsulta tarda más que el timeout del comando.
            var idsPorDeclaracion = await query
                .Where(x => !string.IsNullOrWhiteSpace(x.Nrodec))
                .GroupBy(x => x.Nrodec)
                .Select(g => g.Max(x => x.Id))
                .ToListAsync();

            var paginaIds = await Orden
                .Apply(_dbContext.Desepla1s.AsNoTracking().Where(x => idsPorDeclaracion.Contains(x.Id)), sortBy, sortDescending)
                .Select(x => x.Id)
                .Skip(Math.Max(0, skip))
                .Take(take > 0 ? take : 15)
                .ToListAsync();

            // Socio y Plantel se relacionan por SCOD/PLACOD (texto, no únicos: un PLACOD se repite por
            // año), así que las filas completas se cargan aparte y se toma una por id.
            var completos = (await _dbContext.Desepla1s
                    .AsNoTracking()
                    .Include(x => x.Socio)
                    .Include(x => x.Plantel)
                    .Where(x => paginaIds.Contains(x.Id))
                    .ToListAsync())
                .GroupBy(x => x.Id)
                .ToDictionary(g => g.Key, g => g.First());

            var items = paginaIds.Distinct().Where(completos.ContainsKey).Select(id => completos[id]).ToList();
            return (items, idsPorDeclaracion.Count);
        }

        private static IOrderedQueryable<Desepla1> ApplyCreationOrder(IQueryable<Desepla1> query)
            => query
                .OrderByDescending(x => x.Fecdecl.HasValue)
                .ThenByDescending(x => x.Fecdecl)
                .ThenByDescending(x => x.FchUsu.HasValue)
                .ThenByDescending(x => x.FchUsu)
                .ThenByDescending(x => x.Id);

        private async Task<List<string>> GetPagedDeclarationKeysAsync(int skip, int take, string? filtro)
        {
            IQueryable<Desepla1> query = _dbContext.Desepla1s.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            var orderedQuery = query
                .Where(x => !string.IsNullOrWhiteSpace(x.Nrodec))
                .GroupBy(x => x.Nrodec)
                .Select(g => new
                {
                    Nrodec = g.Key,
                    HasFecdecl = g.Max(x => x.Fecdecl.HasValue),
                    Fecdecl = g.Max(x => x.Fecdecl),
                    HasFchUsu = g.Max(x => x.FchUsu.HasValue),
                    FchUsu = g.Max(x => x.FchUsu),
                    Id = g.Max(x => x.Id)
                })
                .OrderByDescending(x => x.HasFecdecl)
                .ThenByDescending(x => x.Fecdecl)
                .ThenByDescending(x => x.HasFchUsu)
                .ThenByDescending(x => x.FchUsu)
                .ThenByDescending(x => x.Id);

            IQueryable<string> keyQuery = orderedQuery.Select(x => x.Nrodec);

            if (skip > 0)
            {
                keyQuery = keyQuery.Skip(skip);
            }

            if (take > 0)
            {
                keyQuery = keyQuery.Take(take);
            }

            return await keyQuery.ToListAsync();
        }

        private static List<Desepla1> OrderAndDeduplicateByKeys(List<Desepla1> items, IReadOnlyList<string> pageKeys)
        {
            var deduped = DeduplicateByNrodec(items);
            var lookup = deduped
                .Where(x => !string.IsNullOrWhiteSpace(x.Nrodec))
                .GroupBy(x => x.Nrodec, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var ordered = new List<Desepla1>(pageKeys.Count);
            foreach (var key in pageKeys)
            {
                if (lookup.TryGetValue(key, out var item))
                {
                    ordered.Add(item);
                }
            }

            return ordered;
        }

        private static List<Desepla1> DeduplicateByNrodec(List<Desepla1> items)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<Desepla1>();

            foreach (var item in items)
            {
                var key = item.Nrodec?.Trim() ?? string.Empty;
                if (seen.Add(key))
                {
                    result.Add(item);
                }
            }

            return result;
        }
    }
}

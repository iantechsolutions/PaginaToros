using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Shared.Helpers;
using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using static System.Net.WebRequestMethods;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class CertifsemanRepositorio : ICertifsemanRepositorio
    {
        private readonly hereford_prContext _dbContext;

        public CertifsemanRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<Certifseman>> Lista(int skip, int take)
        {
            try
            {
                var items = await GetOrderedItems(includeNavigation: true);
                var uniqueItems = RemoveDuplicatesByBusinessKey(items);

                return ApplyPaging(uniqueItems, skip, take);
            }
            catch
            {
                throw;
            }
        }


        public async Task<Certifseman> Obtener(Expression<Func<Certifseman, bool>> filtro = null)
        {
            try
            {
                return await _dbContext.Certifsemen.Where(filtro).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Busca el certificado que ocupa la misma clave de negocio. La numeracion de
        /// certificados la lleva cada centro, asi que el mismo NRO_CERT + HBA emitido
        /// por dos centros distintos son dos certificados distintos: sin NROCEN en la
        /// busqueda el alta rechazaba certificados validos por duplicados ajenos.
        /// </summary>
        public async Task<Certifseman?> ObtenerPorClave(string? nrocen, string nroCert, string hba, int? excludeId = null)
        {
            try
            {
                var normalizedNrocen = NormalizeKeyPart(nrocen);
                var normalizedNroCert = NormalizeKeyPart(nroCert);
                var normalizedHba = NormalizeKeyPart(hba);

                var query = _dbContext.Certifsemen
                    .AsNoTracking()
                    .Include(x => x.Socio)
                    .Include(x => x.Centro)
                    .Where(x => (x.Nrocen ?? string.Empty).Trim() == normalizedNrocen
                             && (x.NroCert ?? string.Empty).Trim() == normalizedNroCert
                             && (x.Hba ?? string.Empty).Trim() == normalizedHba);

                if (excludeId.HasValue)
                {
                    query = query.Where(x => x.Id != excludeId.Value);
                }

                return await ApplyCreationOrder(query).FirstOrDefaultAsync();
            }
            catch
            {
                throw;
            }
        }

        public async Task<List<Certifseman>> LimitadosFiltrados(int skip, int take, string filtro = null)
        {
            try
            {
                IQueryable<Certifseman> query = _dbContext.Certifsemen
                    .AsNoTracking()
                    .Include(x => x.Socio)
                    .Include(x => x.Centro);

                if (!string.IsNullOrWhiteSpace(filtro))
                    query = query.Where(filtro); 

                query = ApplyCreationOrder(query);

                if (skip > 0)
                {
                    query = query.Skip(skip);
                }

                if (take > 0)
                {
                    query = query.Take(take);
                }

                var items = await query.ToListAsync();
                var uniqueItems = RemoveDuplicatesByBusinessKey(items);
                return uniqueItems;
            }
            catch
            {
                throw;
            }
        }


        public async Task<List<Certifseman>> LimitadosFiltradosNoInclude(int skip, int take, string filtro = null)
        {
            try
            {
                IQueryable<Certifseman> query = _dbContext.Certifsemen.AsNoTracking();

                if (!string.IsNullOrWhiteSpace(filtro))
                {
                    query = query.Where(filtro);
                }

                query = ApplyCreationOrder(query);

                if (skip > 0)
                {
                    query = query.Skip(skip);
                }

                if (take > 0)
                {
                    query = query.Take(take);
                }

                var items = await query.ToListAsync();
                var uniqueItems = RemoveDuplicatesByBusinessKey(items);
                return uniqueItems;
            }
            catch
            {
                throw;
            }
        }

        // Campos ordenables del listado (SearchPaged). Coinciden con la Property de las columnas de
        // Client/Pages/Certificados/Certificados.razor. Los códigos guardados como texto se ordenan
        // por valor cuando son números (OrdenNatural).
        public const string SortFechaCreacion = "FchUsu";

        public static readonly IReadOnlyDictionary<string, Func<Certifseman, object?>> SortKeys =
            new Dictionary<string, Func<Certifseman, object?>>(StringComparer.Ordinal)
            {
                [SortFechaCreacion] = x => x.FchUsu,
                [nameof(Certifseman.TipoCert)] = x => x.TipoCert,
                ["Centro.Nombre"] = x => x.Centro?.Nombre,
                ["Socio.Nombre"] = x => x.Socio?.Nombre,
                [nameof(Certifseman.Tatpart)] = x => x.Tatpart,
                [nameof(Certifseman.Hba)] = x => OrdenNatural.Clave(x.Hba),
                [nameof(Certifseman.NomDad)] = x => x.NomDad,
                [nameof(Certifseman.Apodacion)] = x => x.Apodacion,
                [nameof(Certifseman.NrTsan)] = x => OrdenNatural.Clave(x.NrTsan),
                [nameof(Certifseman.NrInsd)] = x => OrdenNatural.Clave(x.NrInsd),
                [nameof(Certifseman.NrDosiOr)] = x => OrdenNatural.Clave(x.NrDosiOr),
                [nameof(Certifseman.NrDosi)] = x => x.NrDosi,
                [nameof(Certifseman.TipEnv)] = x => x.TipEnv,
                [nameof(Certifseman.Variedad)] = x => x.Variedad,
            };

        /// <summary>
        /// Página del listado de certificados con el total real. Los duplicados por clave de listado
        /// (Nrocri + NroCert + Hba) se descartan sobre TODO el conjunto filtrado, en orden de creación
        /// (se queda el más reciente, igual que antes), y recién después se ordena y pagina: así una
        /// página no trae menos filas ni repite un certificado que ya apareció en otra.
        /// El conjunto se trae proyectado a los campos de orden y clave; las filas completas (con socio
        /// y centro) se cargan solo para la página.
        /// </summary>
        public async Task<(List<Certifseman> Items, int TotalCount)> SearchPagedAsync(
            int skip,
            int take,
            string? filtro,
            string? sortBy,
            bool sortDescending)
        {
            if (take <= 0)
            {
                take = 15;
            }

            IQueryable<Certifseman> query = _dbContext.Certifsemen.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(filtro);
            }

            var filas = await ApplyCreationOrder(query)
                .Select(x => new Certifseman
                {
                    Id = x.Id,
                    Nrocri = x.Nrocri,
                    NroCert = x.NroCert,
                    Hba = x.Hba,
                    FchUsu = x.FchUsu,
                    TipoCert = x.TipoCert,
                    Tatpart = x.Tatpart,
                    NomDad = x.NomDad,
                    Apodacion = x.Apodacion,
                    NrTsan = x.NrTsan,
                    NrInsd = x.NrInsd,
                    NrDosiOr = x.NrDosiOr,
                    NrDosi = x.NrDosi,
                    TipEnv = x.TipEnv,
                    Variedad = x.Variedad,
                    Centro = x.Centro != null ? new Centrosium { Nombre = x.Centro.Nombre } : null,
                    Socio = x.Socio != null ? new Socio { Nombre = x.Socio.Nombre } : null,
                })
                .ToListAsync();

            var unicos = RemoveDuplicatesByBusinessKey(filas);
            var paginaIds = ApplySearchOrder(unicos, sortBy, sortDescending)
                .Skip(Math.Max(0, skip))
                .Take(take)
                .Select(x => x.Id)
                .ToList();

            // Socio y Centro se relacionan por SCOD/NROCEN (texto, no únicos en la base): un mismo
            // certificado puede volver repetido del join, así que se toma una fila por id.
            var completos = (await _dbContext.Certifsemen
                    .AsNoTracking()
                    .Include(x => x.Socio)
                    .Include(x => x.Centro)
                    .Where(x => paginaIds.Contains(x.Id))
                    .ToListAsync())
                .GroupBy(x => x.Id)
                .ToDictionary(g => g.Key, g => g.First());

            var items = paginaIds.Where(completos.ContainsKey).Select(id => completos[id]).ToList();
            return (items, unicos.Count);
        }

        /// <summary>
        /// Orden del listado sobre certificados ya deduplicados. Sin campo válido se conserva el orden
        /// de creación (FCH_USU más reciente primero, vacíos al final, empate por id). El resto sigue
        /// las reglas de <see cref="InMemorySort"/>: vacíos al final y empates por id descendente.
        /// </summary>
        public static List<Certifseman> ApplySearchOrder(IEnumerable<Certifseman> items, string? sortBy, bool descending)
        {
            var field = sortBy?.Trim();
            return field != null && SortKeys.TryGetValue(field, out var key)
                ? InMemorySort.OrderNullsLast(items, key, descending, x => x.Id)
                : InMemorySort.OrderNullsLast(items, SortKeys[SortFechaCreacion], descending: true, x => x.Id);
        }

        public async Task<bool> Eliminar(Certifseman entidad)
        {
            try
            {
                _dbContext.Certifsemen.Remove(entidad);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Certifseman> Crear(Certifseman entidad)
        {
            try
            {
                Console.WriteLine("SE CREA CERTIFICADO");
                Console.WriteLine(entidad);
                entidad.FchUsu ??= DateTime.Now;
                _dbContext.Set<Certifseman>().Add(entidad);
                await _dbContext.SaveChangesAsync();
                return entidad;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Editar(Certifseman entidad)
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

        public async Task<bool> UpdateNrDosiAsync(int id, int nrDosi)
        {
            try
            {
                var entity = await _dbContext.Certifsemen.FirstOrDefaultAsync(e => e.Id == id);
                if (entity == null) return false;

                entity.NrDosi = nrDosi;
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                throw;
            }
        }


        public async Task<IQueryable<Certifseman>> Consultar(Expression<Func<Certifseman, bool>> filtro = null)
        {
            IQueryable<Certifseman> queryEntidad = filtro == null
                    ? _dbContext.Certifsemen.Take(30)  // Apply Take(30) before filtering
                    : _dbContext.Certifsemen.Where(filtro);

            return queryEntidad;
        }

            

        public async Task<int> CantidadTotal()
        {
            try
            {
                var items = await _dbContext.Certifsemen
                    .AsNoTracking()
                    .ToListAsync();

                return RemoveDuplicatesByBusinessKey(items).Count;
            }
            catch
            {
                throw;
            }
        }

        public static List<Certifseman> RemoveDuplicatesByBusinessKey(IEnumerable<Certifseman> items)
        {
            var uniqueItems = new List<Certifseman>();
            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                var key = BuildBusinessKey(item);
                if (seenKeys.Add(key))
                {
                    uniqueItems.Add(item);
                }
            }

            return uniqueItems;
        }

        private async Task<List<Certifseman>> GetOrderedItems(bool includeNavigation)
        {
            IQueryable<Certifseman> query = _dbContext.Certifsemen.AsNoTracking();

            if (includeNavigation)
            {
                query = query.Include(x => x.Socio)
                             .Include(x => x.Centro);
            }

            var ordered = ApplyCreationOrder(query);
            return await ordered.ToListAsync();
        }

        private static List<Certifseman> ApplyPaging(List<Certifseman> items, int skip, int take)
        {
            if (skip < 0)
            {
                skip = 0;
            }

            if (take <= 0)
            {
                return items.Skip(skip).ToList();
            }

            return items.Skip(skip).Take(take).ToList();
        }

        private static string BuildBusinessKey(Certifseman item)
            => $"{NormalizeKeyPart(item.Nrocri)}|{NormalizeKeyPart(item.NroCert)}|{NormalizeKeyPart(item.Hba)}";

        private static string NormalizeKeyPart(string? value)
            => (value ?? string.Empty).Trim();

        private static IOrderedQueryable<Certifseman> ApplyCreationOrder(IQueryable<Certifseman> query)
            => query
                .OrderByDescending(x => x.FchUsu.HasValue)
                .ThenByDescending(x => x.FchUsu)
                .ThenByDescending(x => x.Id);
    }
}

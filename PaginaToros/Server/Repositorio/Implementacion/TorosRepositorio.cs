using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Globalization;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace PaginaToros.Server.Repositorio.Implementacion
{
    public class TorosRepositorio : ITorosRepositorio
    {
        private static readonly string[] ActiveEstadoCodes = new[] { "1", "2", "3", "4", "5" };
        private static readonly string[] TipoToroCodes = new[] { "P", "S", "GP", "A" };
        private static readonly Regex SearchChipPrefixRegex = new(@"^(?:(?:buscar|socio|propietario)\s*:\s*)+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly hereford_prContext _dbContext;

        public TorosRepositorio(hereford_prContext dbContext)
        {
            _dbContext = dbContext;
        }

        private static string NormalizeDynamicFilter(string? filtro)
        {
            if (string.IsNullOrWhiteSpace(filtro))
                return null!;

            var f = filtro.Trim();
            f = Regex.Replace(f, @"(?<!=)=(?!=)", "==");
            f = f.Replace("Socio.Id==", "Socio.Id == ")
                 .Replace("CodEstado==", "CodEstado == ")
                 .Replace("TipToro==", "TipToro == ")
                 .Replace("Variedad==", "Variedad == ");

            return f;
        }

        private IQueryable<Torosuni> BaseQuery(
            bool includeSocio = true,
            bool includeEstablecimiento = false)
        {
            var query = _dbContext.Torosunis
                .AsNoTracking()
                .AsSplitQuery();

            if (includeSocio)
            {
                query = query.Include(t => t.Socio);
            }

            if (includeEstablecimiento)
            {
                query = query.Include(t => t.Establecimiento);
            }

            return query;
        }

        /// <summary>
        /// Orden del listado de toros. Las claves son las de <c>TorosFilterRequest.SortBy</c> (sin
        /// distinguir mayúsculas) y coinciden con el selector de Client/Pages/Toros/Toros.razor.
        /// Por defecto (o con "estado" descendente): activos primero y después el último cargado.
        /// Reglas comunes a los listados: los vacíos van siempre al final, en ambas direcciones, y
        /// los empates se resuelven por el último cargado (CreatedAt y después Id, descendentes).
        /// </summary>
        private static IQueryable<Torosuni> ApplyOrdering(
            IQueryable<Torosuni> query,
            TorosFilterRequest request)
        {
            var descending = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase)
                || string.Equals(request.SortDirection, "descending", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Torosuni> ordered;
            switch (request.SortBy?.Trim().ToLowerInvariant())
            {
                case "estado" when !descending:
                    ordered = query.OrderBy(t => t.CodEstado == "1" ? 1 : 0);
                    break;
                case "propietario":
                    ordered = EmptiesLast(
                        query,
                        t => t.Socio == null || t.Socio.Nombre == null || t.Socio.Nombre == "",
                        t => t.Socio != null && t.Socio.Nombre != "" ? t.Socio.Nombre : null,
                        descending);
                    break;
                case "establecimiento":
                    ordered = EmptiesLast(
                        query,
                        t => t.Establecimiento == null || t.Establecimiento.Nombre == null || t.Establecimiento.Nombre == "",
                        t => t.Establecimiento != null && t.Establecimiento.Nombre != "" ? t.Establecimiento.Nombre : null,
                        descending);
                    break;
                case "nombretoro":
                    ordered = EmptiesLast(query, t => t.NomDad == null || t.NomDad == "", t => t.NomDad == "" ? null : t.NomDad, descending);
                    break;
                case "fechas":
                    ordered = EmptiesLast(query, t => t.Fechasba == null || t.Fechasba.Length < 10, BuildFechaSSortKey(), descending);
                    break;
                case "hba":
                    ordered = EmptiesLast(query, t => t.Hba == null || t.Hba == "", t => t.Hba == "" ? null : t.Hba, descending);
                    break;
                case "tatuaje":
                    ordered = EmptiesLast(query, t => t.Tatpart == null || t.Tatpart == "", t => t.Tatpart == "" ? null : t.Tatpart, descending);
                    break;
                case "fechanacimiento":
                    ordered = EmptiesLast(query, t => t.Nacido == null, t => t.Nacido, descending);
                    break;
                case "createdat":
                    return descending
                        ? query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
                        : query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id);
                default:
                    // Sin orden, "estado" descendente o una clave desconocida: activos primero.
                    ordered = query.OrderBy(t => t.CodEstado == "1" ? 0 : 1);
                    break;
            }

            return ordered
                .ThenByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id);
        }

        private static IOrderedQueryable<Torosuni> EmptiesLast<TKey>(
            IQueryable<Torosuni> query,
            Expression<Func<Torosuni, bool>> isEmpty,
            Expression<Func<Torosuni, TKey>> keySelector,
            bool descending)
        {
            var emptiesLast = query.OrderBy(isEmpty);
            return descending ? emptiesLast.ThenByDescending(keySelector) : emptiesLast.ThenBy(keySelector);
        }

        private static Expression<Func<Torosuni, string?>> BuildFechaSSortKey()
        {
            // FECHASBA es texto dd/MM/yyyy: se reordena a yyyyMMdd para comparar como fecha.
            return t => t.Fechasba != null && t.Fechasba.Length >= 10
                ? t.Fechasba.Substring(6, 4) + t.Fechasba.Substring(3, 2) + t.Fechasba.Substring(0, 2)
                : null;
        }

        public async Task<List<Torosuni>> Lista(int skip, int take)
        {
            if (take == 0)
            {
                take = int.MaxValue;
            }

            return await BaseQuery(includeSocio: true, includeEstablecimiento: true)
                .OrderBy(t => t.CodEstado == "1" ? 0 : 1)
                .ThenByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync();
        }

        public async Task<Respuesta<Torosuni>> GetById(int id)
        {
            var toro = await BaseQuery(includeSocio: true, includeEstablecimiento: true)
                .FirstOrDefaultAsync(x => x.Id == id);

            return new Respuesta<Torosuni>
            {
                Exito = toro != null ? 1 : 0,
                Mensaje = toro != null ? "Éxito" : $"No existe toro con Id {id}",
                List = toro
            };
        }

        public async Task<Torosuni> Obtener(Expression<Func<Torosuni, bool>> filtro = null!)
        {
            return await BaseQuery(includeSocio: true, includeEstablecimiento: true)
                .FirstOrDefaultAsync(filtro);
        }

        public async Task<List<Torosuni>> LimitadosFiltrados(int skip, int take, string filtro = null!)
        {
            if (take == 0)
            {
                take = int.MaxValue;
            }

            var query = BaseQuery(includeSocio: true, includeEstablecimiento: true);
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(NormalizeDynamicFilter(filtro));
            }

            return await query
                .OrderBy(t => t.CodEstado == "1" ? 0 : 1)
                .ThenByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync();
        }

        public async Task<List<Torosuni>> LimitadosFiltradosNoInclude(int skip, int take, string filtro = null!)
        {
            if (take == 0)
            {
                take = int.MaxValue;
            }

            var query = BaseQuery(includeSocio: false, includeEstablecimiento: false);
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(NormalizeDynamicFilter(filtro));
            }

            return await query
                .OrderBy(t => t.CodEstado == "1" ? 0 : 1)
                .ThenByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync();
        }

        public async Task<(List<Torosuni> Items, int TotalCount)> SearchAsync(
            TorosFilterRequest request,
            IReadOnlyCollection<int>? allowedSocioIds = null,
            bool restrictToAllowedSocios = false)
        {
            request ??= new TorosFilterRequest();

            var normalizedTake = request.Take <= 0 ? 15 : request.Take;
            var normalizedSkip = request.Skip < 0 ? 0 : request.Skip;

            var query = ApplyServerFilters(
                BaseQuery(includeSocio: true, includeEstablecimiento: true),
                request,
                allowedSocioIds,
                restrictToAllowedSocios);
            query = ApplyOrdering(query, request);

            var needsClientDateFilter = request.FechaSDesde.HasValue || request.FechaSHasta.HasValue;
            if (!needsClientDateFilter)
            {
                var totalCount = await query.CountAsync();
                var items = await query
                    .Skip(normalizedSkip)
                    .Take(normalizedTake)
                    .ToListAsync();

                return (items, totalCount);
            }

            var materialized = await query.ToListAsync();
            var filtered = ApplyFechaSFilter(materialized, request.FechaSDesde, request.FechaSHasta).ToList();
            var paged = filtered
                .Skip(normalizedSkip)
                .Take(normalizedTake)
                .ToList();

            return (paged, filtered.Count);
        }

        public async Task<TorosFilterMetadataResponse> GetFilterMetadataAsync(
            TorosFilterRequest request,
            IReadOnlyCollection<int>? allowedSocioIds = null,
            bool restrictToAllowedSocios = false)
        {
            request ??= new TorosFilterRequest();
            request.SocioIds ??= new List<int>();

            var response = new TorosFilterMetadataResponse
            {
                Estados = BuildEstadoOptions(),
                TiposToro = BuildTipoToroOptions()
            };

            var hasSocioScope = request.SocioId.HasValue
                || request.SocioIds.Count > 0
                || restrictToAllowedSocios;

            if (hasSocioScope)
            {
                var scopedQuery = ApplySecurityScope(
                    BaseQuery(includeSocio: true, includeEstablecimiento: false),
                    allowedSocioIds,
                    restrictToAllowedSocios);

                if (request.SocioId.HasValue)
                {
                    scopedQuery = scopedQuery.Where(t => t.Socio != null && t.Socio.Id == request.SocioId.Value);
                }
                else if (request.SocioIds.Count > 0)
                {
                    scopedQuery = scopedQuery.Where(t => t.Socio != null && request.SocioIds.Contains(t.Socio.Id));
                }

                response.Socios = await scopedQuery
                    .Where(t => t.Socio != null)
                    .Select(t => t.Socio!)
                    .Distinct()
                    .OrderBy(s => s.Nombre)
                    .Select(s => new SocioLookupItemDTO
                    {
                        Id = s.Id,
                        Scod = s.Scod ?? string.Empty,
                        NumeroSocio = s.Codpos2 ?? string.Empty,
                        Nombre = s.Nombre ?? string.Empty,
                        DisplayName = string.IsNullOrWhiteSpace(s.Codpos2)
                            ? (s.Nombre ?? string.Empty)
                            : $"{s.Codpos2} - {s.Nombre}"
                    })
                    .ToListAsync();

                response.ShowSocioSelector = response.Socios.Count > 1;
            }

            var variedadQuery = ApplySecurityScope(
                _dbContext.Torosunis.AsNoTracking().Include(t => t.Socio),
                allowedSocioIds,
                restrictToAllowedSocios);

            if (request.SocioId.HasValue)
            {
                variedadQuery = variedadQuery.Where(t => t.Socio != null && t.Socio.Id == request.SocioId.Value);
            }
            else if (request.SocioIds?.Count > 0)
            {
                variedadQuery = variedadQuery.Where(t => t.Socio != null && request.SocioIds.Contains(t.Socio.Id));
            }

            if (hasSocioScope)
            {
                response.Variedades = await variedadQuery
                    .Where(t => !string.IsNullOrWhiteSpace(t.Variedad))
                    .Select(t => t.Variedad!)
                    .Distinct()
                    .OrderBy(v => v)
                    .Select(v => new TorosFilterOptionDTO { Value = v, Label = v })
                    .ToListAsync();
            }

            if (!hasSocioScope)
            {
                return response;
            }

            var establishmentQuery = ApplySecurityScope(
                _dbContext.Torosunis
                    .AsNoTracking()
                    .Include(t => t.Socio)
                    .Include(t => t.Establecimiento),
                allowedSocioIds,
                restrictToAllowedSocios);

            if (request.SocioId.HasValue)
            {
                establishmentQuery = establishmentQuery.Where(t => t.Socio != null && t.Socio.Id == request.SocioId.Value);
            }
            else if (request.SocioIds.Count > 0)
            {
                establishmentQuery = establishmentQuery.Where(t => t.Socio != null && request.SocioIds.Contains(t.Socio.Id));
            }

            response.HasSinEstablecimientoOption = await establishmentQuery.AnyAsync(t => !t.EstablecimientoId.HasValue);
            response.Establecimientos = await establishmentQuery
                .Where(t => t.EstablecimientoId.HasValue && t.Establecimiento != null)
                .GroupBy(t => new { t.EstablecimientoId, t.Establecimiento!.Nombre, t.Establecimiento.Ecod })
                .OrderBy(g => g.Key.Nombre)
                .Select(g => new TorosFilterOptionDTO
                {
                    IntValue = g.Key.EstablecimientoId,
                    Value = g.Key.EstablecimientoId!.Value.ToString(),
                    Label = string.IsNullOrWhiteSpace(g.Key.Ecod)
                        ? (g.Key.Nombre ?? string.Empty)
                        : $"{g.Key.Ecod} - {g.Key.Nombre}"
                })
                .ToListAsync();

            response.ShowEstablecimientoSelector = response.Establecimientos.Count > 1
                || response.HasSinEstablecimientoOption;

            return response;
        }

        public async Task<bool> Eliminar(Torosuni entidad)
        {
            _dbContext.Torosunis.Remove(entidad);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<Torosuni> Crear(Torosuni entidad)
        {
            _dbContext.Set<Torosuni>().Add(entidad);
            await _dbContext.SaveChangesAsync();
            return entidad;
        }

        public async Task<bool> Editar(Torosuni entidad)
        {
            _dbContext.Update(entidad);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<IQueryable<Torosuni>> Consultar(Expression<Func<Torosuni, bool>> filtro = null!)
        {
            var query = BaseQuery(includeSocio: true, includeEstablecimiento: true);
            if (filtro != null)
            {
                query = query.Where(filtro);
            }

            return await Task.FromResult(query);
        }

        public async Task<int> CantidadTotal()
        {
            return await _dbContext.Torosunis.CountAsync();
        }

        public async Task<int> CantidadFiltrada(string? filtro = null)
        {
            var query = BaseQuery(includeSocio: true, includeEstablecimiento: false);
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(NormalizeDynamicFilter(filtro));
            }

            return await query.CountAsync();
        }

        private IQueryable<Torosuni> ApplyServerFilters(
            IQueryable<Torosuni> query,
            TorosFilterRequest request,
            IReadOnlyCollection<int>? allowedSocioIds,
            bool restrictToAllowedSocios)
        {
            query = ApplySecurityScope(query, allowedSocioIds, restrictToAllowedSocios);

            if (request.SocioId.HasValue)
            {
                query = query.Where(t => t.Socio != null && t.Socio.Id == request.SocioId.Value);
            }
            else if (request.SocioIds?.Count > 0)
            {
                query = query.Where(t => t.Socio != null && request.SocioIds.Contains(t.Socio.Id));
            }

            if (request.EstablecimientoId.HasValue)
            {
                query = query.Where(t => t.EstablecimientoId == request.EstablecimientoId.Value);
            }
            else if (request.IncluirSinEstablecimiento)
            {
                query = query.Where(t => !t.EstablecimientoId.HasValue);
            }

            if (!string.IsNullOrWhiteSpace(request.Estado))
            {
                query = query.Where(t => t.CodEstado == request.Estado);
            }

            if (!string.IsNullOrWhiteSpace(request.TipoToro))
            {
                query = query.Where(t => t.TipToro == request.TipoToro);
            }

            if (!string.IsNullOrWhiteSpace(request.Variedad))
            {
                query = query.Where(t => t.Variedad == request.Variedad);
            }

            if (!string.IsNullOrWhiteSpace(request.NombreToro))
            {
                var nombreToro = request.NombreToro.Trim();
                query = query.Where(t => t.NomDad != null && t.NomDad.Contains(nombreToro));
            }

            if (request.NroOrden.HasValue)
            {
                query = query.Where(t => t.Sbcod == request.NroOrden.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Hba))
            {
                var hba = request.Hba.Trim();
                query = query.Where(t => t.Hba != null && t.Hba.Contains(hba));
            }

            if (!string.IsNullOrWhiteSpace(request.Tatuaje))
            {
                var tatuaje = request.Tatuaje.Trim();
                query = query.Where(t => t.Tatpart != null && t.Tatpart.Contains(tatuaje));
            }

            if (!string.IsNullOrWhiteSpace(request.TipAdn))
            {
                var tipAdn = request.TipAdn.Trim();
                query = query.Where(t => t.NrTsan != null && t.NrTsan.Contains(tipAdn));
            }

            if (request.FechaNacimientoDesde.HasValue)
            {
                var desde = request.FechaNacimientoDesde.Value.Date;
                query = query.Where(t => t.Nacido.HasValue && t.Nacido.Value.Date >= desde);
            }

            if (request.FechaNacimientoHasta.HasValue)
            {
                var hasta = request.FechaNacimientoHasta.Value.Date;
                query = query.Where(t => t.Nacido.HasValue && t.Nacido.Value.Date <= hasta);
            }

            if (!string.IsNullOrWhiteSpace(request.SearchText))
            {
                query = ApplySearchFilter(query, request.SearchText.Trim());
            }

            return query;
        }

        private IQueryable<Torosuni> ApplySecurityScope(
            IQueryable<Torosuni> query,
            IReadOnlyCollection<int>? allowedSocioIds,
            bool restrictToAllowedSocios)
        {
            if (!restrictToAllowedSocios)
            {
                return query;
            }

            if (allowedSocioIds == null || allowedSocioIds.Count == 0)
            {
                return query.Where(_ => false);
            }

            return query.Where(t => t.Socio != null && allowedSocioIds.Contains(t.Socio.Id));
        }

        private IQueryable<Torosuni> ApplySearchFilter(IQueryable<Torosuni> query, string searchText)
        {
            // El texto puede venir copiado de un chip ("Socio: 5474 - JORGE BUSTILLO") o persistido en ?q= de la URL.
            var normalized = SearchChipPrefixRegex.Replace(searchText.Trim(), string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return query;
            }

            var isNumber = int.TryParse(normalized, out var numericValue);

            query = query.Where(t =>
                (t.Socio != null && t.Socio.Nombre != null && t.Socio.Codpos2 != null &&
                    EF.Functions.Like(t.Socio.Codpos2.Trim() + " - " + t.Socio.Nombre.Trim(), $"%{normalized}%")) ||
                (t.Socio != null && t.Socio.Nombre != null && t.Socio.Scod != null &&
                    EF.Functions.Like(t.Socio.Scod.Trim() + " - " + t.Socio.Nombre.Trim(), $"%{normalized}%")) ||
                (t.NomDad != null && EF.Functions.Like(t.NomDad, $"%{normalized}%")) ||
                (t.Hba != null && EF.Functions.Like(t.Hba, $"%{normalized}%")) ||
                (t.Tatpart != null && EF.Functions.Like(t.Tatpart, $"%{normalized}%")) ||
                (t.NrTsan != null && EF.Functions.Like(t.NrTsan, $"%{normalized}%")) ||
                (t.Socio != null && t.Socio.Nombre != null && EF.Functions.Like(t.Socio.Nombre, $"%{normalized}%")) ||
                (t.Socio != null && t.Socio.Codpos2 != null && EF.Functions.Like(t.Socio.Codpos2, $"%{normalized}%")) ||
                (t.Socio != null && t.Socio.Scod != null && EF.Functions.Like(t.Socio.Scod, $"%{normalized}%")) ||
                (isNumber && t.Sbcod == numericValue));

            return query;
        }

        private static IEnumerable<Torosuni> ApplyFechaSFilter(
            IEnumerable<Torosuni> items,
            DateTime? desde,
            DateTime? hasta)
        {
            var normalizedDesde = desde?.Date;
            var normalizedHasta = hasta?.Date;

            foreach (var item in items)
            {
                if (!TryParseFechaS(item.Fechasba, out var fecha))
                {
                    if (normalizedDesde.HasValue || normalizedHasta.HasValue)
                    {
                        continue;
                    }
                }

                if (normalizedDesde.HasValue && fecha < normalizedDesde.Value)
                {
                    continue;
                }

                if (normalizedHasta.HasValue && fecha > normalizedHasta.Value)
                {
                    continue;
                }

                yield return item;
            }
        }

        private static bool TryParseFechaS(string? value, out DateTime fecha)
        {
            return DateTime.TryParseExact(
                value,
                "dd/MM/yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out fecha);
        }

        private static List<TorosFilterOptionDTO> BuildEstadoOptions()
        {
            return new List<TorosFilterOptionDTO>
            {
                new() { Value = "1", Label = "Activo" },
                new() { Value = "2", Label = "Inactivo" },
                new() { Value = "3", Label = "Inexistente" },
                new() { Value = "4", Label = "Muerto" },
                new() { Value = "5", Label = "Vendido" }
            };
        }

        private static List<TorosFilterOptionDTO> BuildTipoToroOptions()
        {
            return new List<TorosFilterOptionDTO>
            {
                new() { Value = "P", Label = "Puro Pedigree (SRA)" },
                new() { Value = "S", Label = "S/" },
                new() { Value = "GP", Label = "Ganador de prueba" },
                new() { Value = "A", Label = "Patagónico" }
            };
        }
    }
}

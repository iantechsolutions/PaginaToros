using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace PaginaToros.Server.Utilidades
{
    /// <summary>
    /// Lista blanca de campos por los que se puede ordenar un listado paginado, traducida a SQL.
    /// Cada clave coincide con la <c>Property</c> de la columna de la grilla (y con la
    /// <c>SortField.Key</c> del cliente). Reglas comunes a todos los listados, las mismas que
    /// <c>InMemorySort</c> en el cliente:
    /// <list type="bullet">
    /// <item>los vacíos (NULL o texto vacío) van siempre al final, en ambas direcciones;</item>
    /// <item>los empates se resuelven por el último cargado primero (id descendente);</item>
    /// <item>una clave desconocida (o ninguna) usa el orden por defecto del listado.</item>
    /// </list>
    /// </summary>
    public sealed class SortMap<T>
    {
        private readonly Dictionary<string, Func<IQueryable<T>, bool, IOrderedQueryable<T>>> _sorts = new(StringComparer.Ordinal);
        private readonly Expression<Func<T, int>> _id;
        private readonly Func<IQueryable<T>, IOrderedQueryable<T>> _defaultOrder;

        /// <param name="id">Clave de desempate (AUTO_INCREMENT = orden de carga).</param>
        /// <param name="defaultOrder">Orden cuando no se pide uno válido.</param>
        public SortMap(Expression<Func<T, int>> id, Func<IQueryable<T>, IOrderedQueryable<T>> defaultOrder)
        {
            _id = id;
            _defaultOrder = defaultOrder;
        }

        /// <summary>El orden por defecto es uno de los campos registrados, en la dirección indicada.</summary>
        public SortMap(Expression<Func<T, int>> id, string defaultKey, bool defaultDescending)
        {
            _id = id;
            _defaultOrder = query => _sorts.TryGetValue(defaultKey, out var apply)
                ? apply(query, defaultDescending)
                : throw new InvalidOperationException($"El orden por defecto '{defaultKey}' no está registrado.");
        }

        public IEnumerable<string> Keys => _sorts.Keys;

        public bool Contains(string? key) => key != null && _sorts.ContainsKey(key.Trim());

        /// <summary>Campo común: vacíos al final, el campo en la dirección pedida, empate por id descendente.</summary>
        public SortMap<T> Add<TKey>(string key, Expression<Func<T, TKey>> selector)
        {
            var isEmpty = BuildIsEmpty(selector);
            var value = isEmpty == null ? selector : WithoutEmptyValues(selector, isEmpty);
            _sorts[key] = (query, descending) =>
                (isEmpty == null ? OrderBy(query, value, descending) : ThenBy(query.OrderBy(isEmpty), value, descending))
                    .ThenByDescending(_id);
            return this;
        }

        /// <summary>
        /// Texto que guarda números (códigos con o sin ceros a la izquierda, p. ej. NRO_CERT, ECOD):
        /// largo y después texto da el orden numérico sin convertir en SQL.
        /// </summary>
        public SortMap<T> AddNumericText(string key, Expression<Func<T, string?>> selector)
        {
            var isEmpty = BuildIsEmpty(selector)!;
            var length = Expression.Lambda<Func<T, int>>(
                Expression.Property(selector.Body, nameof(string.Length)),
                selector.Parameters);

            _sorts[key] = (query, descending) =>
                ThenBy(ThenBy(query.OrderBy(isEmpty), length, descending), selector, descending)
                    .ThenByDescending(_id);
            return this;
        }

        /// <summary>Orden de carga: el id en la dirección pedida.</summary>
        public SortMap<T> AddId(string key)
        {
            _sorts[key] = (query, descending) => descending ? query.OrderByDescending(_id) : query.OrderBy(_id);
            return this;
        }

        /// <summary>Orden armado a mano (p. ej. una combinación de campos).</summary>
        public SortMap<T> AddCustom(string key, Func<IQueryable<T>, bool, IOrderedQueryable<T>> apply)
        {
            _sorts[key] = apply;
            return this;
        }

        public IOrderedQueryable<T> Apply(IQueryable<T> query, string? sortBy, bool descending)
        {
            var key = sortBy?.Trim();
            return key != null && _sorts.TryGetValue(key, out var apply)
                ? apply(query, descending)
                : _defaultOrder(query);
        }

        private static IOrderedQueryable<T> OrderBy<TKey>(IQueryable<T> query, Expression<Func<T, TKey>> key, bool descending)
            => descending ? query.OrderByDescending(key) : query.OrderBy(key);

        private static IOrderedQueryable<T> ThenBy<TKey>(IOrderedQueryable<T> query, Expression<Func<T, TKey>> key, bool descending)
            => descending ? query.ThenByDescending(key) : query.ThenBy(key);

        /// <summary>
        /// Los vacíos ya quedaron agrupados al final; dentro del grupo NULL y "" (o una relación
        /// inexistente) valen lo mismo, así el empate lo decide el id como en el cliente.
        /// </summary>
        private static Expression<Func<T, TKey>> WithoutEmptyValues<TKey>(Expression<Func<T, TKey>> selector, Expression<Func<T, bool>> isEmpty)
        {
            if (selector.Body.Type.IsValueType && Nullable.GetUnderlyingType(selector.Body.Type) == null)
            {
                return selector;
            }

            var body = Expression.Condition(isEmpty.Body, Expression.Constant(null, selector.Body.Type), selector.Body);
            return Expression.Lambda<Func<T, TKey>>(body, selector.Parameters);
        }

        /// <summary>
        /// <c>x =&gt; x.A == null || x.A.B == null [|| x.A.B == ""]</c>: incluye cada navegación
        /// intermedia para que una relación inexistente cuente como vacío también fuera de SQL.
        /// Devuelve null si el campo no puede estar vacío (tipo de valor no anulable).
        /// </summary>
        private static Expression<Func<T, bool>>? BuildIsEmpty<TKey>(Expression<Func<T, TKey>> selector)
        {
            var body = selector.Body;
            var checks = new List<Expression>();

            for (var current = (body as MemberExpression)?.Expression; current is MemberExpression member; current = member.Expression)
            {
                if (!member.Type.IsValueType)
                {
                    checks.Insert(0, Expression.Equal(member, Expression.Constant(null, member.Type)));
                }
            }

            var canBeNull = !body.Type.IsValueType || Nullable.GetUnderlyingType(body.Type) != null;
            if (canBeNull)
            {
                checks.Add(Expression.Equal(body, Expression.Constant(null, body.Type)));
            }

            if (body.Type == typeof(string))
            {
                checks.Add(Expression.Equal(body, Expression.Constant(string.Empty)));
            }

            if (checks.Count == 0)
            {
                return null;
            }

            var combined = checks.Aggregate(Expression.OrElse);
            return Expression.Lambda<Func<T, bool>>(combined, selector.Parameters);
        }
    }

    public static class SortMapExtensions
    {
        /// <summary>
        /// Página de un listado con el total del conjunto filtrado: cuenta, ordena y pagina en SQL.
        /// <paramref name="take"/> &lt;= 0 usa 15 (tamaño de página de las grillas).
        /// </summary>
        public static async Task<(List<T> Items, int TotalCount)> ToSortedPageAsync<T>(
            this IQueryable<T> query,
            SortMap<T> sort,
            int skip,
            int take,
            string? sortBy,
            bool sortDescending)
        {
            var totalCount = await query.CountAsync();
            var items = await sort.Apply(query, sortBy, sortDescending)
                .Skip(Math.Max(0, skip))
                .Take(take > 0 ? take : 15)
                .ToListAsync();

            return (items, totalCount);
        }
    }
}

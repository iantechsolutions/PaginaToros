using System.Collections.Generic;

namespace PaginaToros.Shared.Models
{
    /// <summary>Página de un listado (SearchPaged) con el total del conjunto filtrado.</summary>
    public class PagedResponse<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
    }
}

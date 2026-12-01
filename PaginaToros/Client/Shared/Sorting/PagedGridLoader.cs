using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using Radzen.Blazor;

namespace PaginaToros.Client.Shared.Sorting
{
    /// <summary>
    /// Estado de una grilla paginada en el servidor (endpoint SearchPaged): filas de la página,
    /// total del conjunto filtrado e indicador de carga. Descarta respuestas viejas cuando el
    /// usuario cambia de página, orden o filtro antes de que vuelva la anterior.
    /// </summary>
    public sealed class PagedGridLoader<T>
    {
        private int _version;

        /// <summary>Null hasta la primera carga (la página muestra el indicador de carga).</summary>
        public List<T>? Items { get; private set; }

        public int Count { get; private set; }

        public bool IsLoading { get; private set; }

        public async Task LoadAsync(
            Func<Task<Respuesta<PagedResponse<T>>>> fetch,
            Action stateHasChanged,
            Func<string, Task>? onError = null)
        {
            var requestId = ++_version;
            IsLoading = true;
            stateHasChanged();

            try
            {
                var response = await fetch();
                if (requestId != _version)
                {
                    return;
                }

                if (response.Exito == 0 || response.List == null)
                {
                    throw new InvalidOperationException(response.Mensaje);
                }

                Items = response.List.Items ?? new List<T>();
                Count = response.List.TotalCount;
            }
            catch (Exception ex)
            {
                if (requestId != _version)
                {
                    return;
                }

                Items = new List<T>();
                Count = 0;
                if (onError != null)
                {
                    await onError(ex.Message);
                }
            }
            finally
            {
                if (requestId == _version)
                {
                    IsLoading = false;
                    stateHasChanged();
                }
            }
        }

        /// <summary>
        /// Al cambiar el orden (o el filtro) se vuelve a la primera página: seguir en la página N de
        /// otro orden muestra registros sin relación con los que se estaban viendo.
        /// </summary>
        public static async Task ReloadFromStartAsync(RadzenDataGrid<T>? grid)
        {
            if (grid == null)
            {
                return;
            }

            if (grid.CurrentPage > 0)
            {
                await grid.FirstPage(true);
            }
            else
            {
                await grid.Reload();
            }
        }
    }
}

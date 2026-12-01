using System;
using System.Collections.Generic;
using System.Linq;

namespace PaginaToros.Shared.Helpers
{
    /// <summary>
    /// Inspector que corresponde a una solicitud de inspección según su establecimiento: el que
    /// tiene asignada la zona del establecimiento (ZONAS.INSPEC) y, si ninguno la tiene (p. ej. la
    /// zona apunta a un inspector dado de baja), el primero de la provincia del establecimiento.
    /// Lo usan el alta de la solicitud (autoselección editable), el servidor (si no viene elegido)
    /// y la impresión de las solicitudes anteriores a 2026-12, que no guardaban inspector.
    /// </summary>
    public static class InspectorSolicitud
    {
        public const string LeyendaAutoseleccion = "Seleccionado según la zona del establecimiento";

        /// <summary>"06", "6" y " 06 " son la misma zona.</summary>
        public static bool MismaZona(string? a, string? b)
        {
            var x = NormalizarZona(a);
            return x.Length > 0 && string.Equals(x, NormalizarZona(b), StringComparison.OrdinalIgnoreCase);
        }

        /// <param name="inspectores">En un orden estable (por id): ante empates gana el primero.</param>
        public static T? PorEstablecimiento<T>(
            IEnumerable<T> inspectores,
            Func<T, IEnumerable<string?>?> zonas,
            Func<T, string?> provincia,
            string? codzonEstablecimiento,
            string? codproEstablecimiento)
            where T : class
        {
            var lista = inspectores.ToList();

            var porZona = lista.FirstOrDefault(i => (zonas(i) ?? Enumerable.Empty<string?>())
                .Any(z => MismaZona(z, codzonEstablecimiento)));
            if (porZona != null || string.IsNullOrWhiteSpace(codproEstablecimiento))
            {
                return porZona;
            }

            return lista.FirstOrDefault(i =>
                string.Equals(provincia(i)?.Trim(), codproEstablecimiento.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizarZona(string? zona) => (zona ?? string.Empty).Trim().TrimStart('0');
    }
}

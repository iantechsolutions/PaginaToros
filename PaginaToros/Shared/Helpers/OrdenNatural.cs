using System.Linq;

namespace PaginaToros.Shared.Helpers
{
    /// <summary>
    /// Clave de orden para códigos guardados como texto (HBA, cantidades, números de inscripción):
    /// los que son solo dígitos se comparan por su valor ("9" antes que "10"); el resto, como texto.
    /// Se usa como valor de <see cref="InMemorySort.OrderNullsLast"/>, que deja los vacíos al final.
    /// </summary>
    public static class OrdenNatural
    {
        private const int Ancho = 20;

        public static string? Clave(string? valor)
        {
            var texto = valor?.Trim();
            if (string.IsNullOrEmpty(texto))
            {
                return null;
            }

            // Los números se rellenan con ceros a la izquierda: comparados como texto quedan en orden
            // numérico y antes que cualquier código con letras.
            return texto.Length <= Ancho && texto.All(char.IsDigit)
                ? texto.PadLeft(Ancho, '0')
                : texto;
        }
    }
}

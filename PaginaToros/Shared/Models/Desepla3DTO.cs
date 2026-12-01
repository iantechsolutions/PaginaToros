using System;
using System.Collections.Generic;

namespace PaginaToros.Shared.Models
{
    public partial class Desepla3DTO
    {
        public int Id { get; set; }
        public string? Tatpart { get; set; }
        public string? Hardb { get; set; }
        public double? Cantv { get; set; }
        public string? Nrodec { get; set; }
        public string? Tipo { get; set; }
        public string? Servicio { get; set; }
        public string? Desde { get; set; }
        public string? Hasta { get; set; }
        public string? Apodo { get; set; }
        // Certificado de semen (CERTIFSEMEN.ID) del que salen las dosis de una
        // línea de inseminación. Null en toros y en líneas anteriores a 2026-12,
        // que se resuelven por HBA (Hardb).
        public int? CertifId { get; set; }
    }
}

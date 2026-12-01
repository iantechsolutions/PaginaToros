using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PaginaToros.Shared.Models
{
    public partial class Solici1DTO
    {
        public string? Codest { get; set; }
        public string? Nrosol { get; set; }
        public DateTime? Fecsol { get; set; }
        public string? Lugar { get; set; }
        public double? Cantor { get; set; }
        public double? Cantvq { get; set; }
        public string? Produc { get; set; }
        public string? Reinsp { get; set; }
        public double? Canvac { get; set; }
        public double? Canvaq { get; set; }
        public int? EdadMinMac { get; set; }
        public int? EdadMaxHem { get; set; }
        public int? EdadMinHem { get; set; }
        public int? EdadMaxMac { get; set; }
        public string? Tyncte { get; set; }
        public string? Banco { get; set; }
        public double? Import { get; set; }
        public DateTime? Fecins { get; set; }
        public sbyte? Ctrl1 { get; set; }
        public sbyte? Ctrl2 { get; set; }
        public DateTime? Fecret { get; set; }
        public DateTime? FchUsu { get; set; }
        public int? CodUsu { get; set; }
        public int Id { get; set; }
        public string? Anio { get; set; }
        /// <summary>
        /// Inspector asignado a la solicitud (INSPECT.ICOD). Se autoselecciona por la zona del
        /// establecimiento y se puede cambiar; NULL en las solicitudes anteriores a 2026-12.
        /// </summary>
        public string? Icod { get; set; }
        public Estable? Establecimiento { get; set; }
        [JsonIgnore]
        public List<Solici1Aux>? ListaAux { get; set; }
    }
}

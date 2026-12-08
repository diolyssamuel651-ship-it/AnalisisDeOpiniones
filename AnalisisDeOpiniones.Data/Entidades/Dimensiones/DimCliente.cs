using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnalisisDeOpiniones.Data.Entidades.Dimensiones
{
    public class DimCliente
    {
        public int ClienteId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? TipoCliente { get; set; }
        public string? Pais { get; set; }
        public string? Ciudad { get; set; }
        public string? RangoEdad { get; set; }
    }
}
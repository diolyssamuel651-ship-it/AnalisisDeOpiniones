using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnalisisDeOpiniones.Data.Entidades.Hechos
{
    // Solo las columnas que necesita FACT_OPINION
    public class FactOpinion
    {
        public string IdOrigen { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public int? ProductoId { get; set; }
        public int? ClienteId { get; set; }
        public string Canal { get; set; } = string.Empty;
        public string Subcanal { get; set; } = string.Empty;
        public string Comentario { get; set; } = string.Empty;
        public int? Puntuacion { get; set; }
        public string? Clasificacion { get; set; }
    }
}
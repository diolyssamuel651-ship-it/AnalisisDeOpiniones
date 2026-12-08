using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnalisisDeOpiniones.Data.Entidades.Dimensiones
{
    public class DimFuente
    {
        public string Canal { get; set; } = string.Empty;
        public string Subcanal { get; set; } = string.Empty;
        public string TipoOrigen { get; set; } = string.Empty;
    }
}
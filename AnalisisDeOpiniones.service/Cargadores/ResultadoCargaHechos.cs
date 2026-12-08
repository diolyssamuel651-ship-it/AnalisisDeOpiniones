using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnalisisDeOpiniones.service.Cargadores
{
    public class ResultadoCargaHechos
    {
        public int Leidas { get; set; }
        public int Descartadas { get; set; }
        public int EliminadasAntes { get; set; }
        public int Insertadas { get; set; }
        public int Existentes { get; set; }
        public int Rechazadas { get; set; }
        public long Milisegundos { get; set; }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AnalisisDeOpiniones.Data.Entidades.Hechos;

namespace AnalisisDeOpiniones.service.Transformadores
{
    public record LoteOpiniones(List<FactOpinion> Opiniones, int Leidas, int SinDatos, int SinFecha, int Duplicadas)
    {
        public int Descartadas => SinDatos + SinFecha + Duplicadas;
    }
}
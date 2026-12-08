using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using AnalisisDeOpiniones.service.Cargadores;

namespace AnalisisDeOpiniones.service.Interfaces
{
    public interface ICargadorDimension
    {
        string Dimension { get; }
        Task<ResultadoCargaDimension> CargarAsync(CancellationToken ct);
    }
}
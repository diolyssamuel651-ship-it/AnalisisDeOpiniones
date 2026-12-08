using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AnalisisDeOpiniones.service.Transformadores;

namespace AnalisisDeOpiniones.service.Interfaces
{
    public interface IConstructorOpiniones
    {
        Task<LoteOpiniones> ConstruirAsync(CancellationToken ct);
    }
}

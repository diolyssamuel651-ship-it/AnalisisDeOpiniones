using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AnalisisDeOpiniones.Data.Entidades.Hechos;

namespace AnalisisDeOpiniones.Data.Interfaces
{
    public interface IHechosRepository
    {
        Task<int> PrepararCargaAsync(CancellationToken ct);
        Task<ResultadoHecho> CargarOpinionAsync(FactOpinion opinion, CancellationToken ct);
    }
}
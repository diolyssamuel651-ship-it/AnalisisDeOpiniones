using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using AnalisisDeOpiniones.Data.Entidades.Dimensiones;
using AnalisisDeOpiniones.Data.Entidades.Resultados;

namespace AnalisisDeOpiniones.Data.Interfaces
{
    public interface IDimensionesRepository
    {
        Task InicializarAsync(CancellationToken ct);
        Task<ResultadoProcedimiento> CargarProductoAsync(DimProducto producto, CancellationToken ct);
        Task<ResultadoProcedimiento> CargarClienteAsync(DimCliente cliente, CancellationToken ct);
        Task<ResultadoProcedimiento> CargarFuenteAsync(DimFuente fuente, CancellationToken ct);
        Task<ResultadoProcedimiento> CargarFechaAsync(DateTime fecha, CancellationToken ct);
    }
}
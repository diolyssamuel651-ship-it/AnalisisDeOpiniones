using System.Diagnostics;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Cargadores
{
    // Pasos comunes: obtener filas, cargarlas una por una y contar resultados
    public abstract class CargadorDimensionBase<T> : ICargadorDimension
    {
        private readonly ILogger _logger;

        protected CargadorDimensionBase(ILogger logger) => _logger = logger;

        public abstract string Dimension { get; }

        protected abstract Task<List<T>> ObtenerFilasAsync(CancellationToken ct);
        protected abstract Task<ResultadoProcedimiento> CargarFilaAsync(T fila, CancellationToken ct);
        protected abstract string Describir(T fila);

        public async Task<ResultadoCargaDimension> CargarAsync(CancellationToken ct)
        {
            var reloj = Stopwatch.StartNew();
            var filas = await ObtenerFilasAsync(ct);
            var resultado = new ResultadoCargaDimension { Dimension = Dimension, Procesadas = filas.Count };

            foreach (var fila in filas)
            {
                var r = await CargarFilaAsync(fila, ct);
                switch (r.Estado)
                {
                    case EstadoCarga.Insertado: resultado.Insertadas++; break;
                    case EstadoCarga.Actualizado: resultado.Actualizadas++; break;
                    case EstadoCarga.Existente: resultado.Existentes++; break;
                    default:
                        resultado.Rechazadas++;
                        _logger.LogWarning("[{Dimension}] Rechazado {Fila}: {Motivo}", Dimension, Describir(fila), r.Mensaje);
                        break;
                }
            }

            resultado.Milisegundos = reloj.ElapsedMilliseconds;
            return resultado;
        }
    }
}
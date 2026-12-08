using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Diagnostics;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Cargadores
{
    public class CargadorFactOpinion : ICargadorHechos
    {
        private readonly IConstructorOpiniones _constructor;
        private readonly IHechosRepository _repositorio;
        private readonly ILogger<CargadorFactOpinion> _logger;

        public string Hecho => "FACT_OPINION";

        public CargadorFactOpinion(IConstructorOpiniones constructor, IHechosRepository repositorio,
                                   ILogger<CargadorFactOpinion> logger)
        {
            _constructor = constructor;
            _repositorio = repositorio;
            _logger = logger;
        }

        public async Task<ResultadoCargaHechos> CargarAsync(CancellationToken ct)
        {
            var reloj = Stopwatch.StartNew();

            // 1. Solo lo necesario: columnas del diseño, sin vacíos ni duplicados
            var lote = await _constructor.ConstruirAsync(ct);
            _logger.LogInformation(
                "{Hecho}: {Leidas} opiniones leídas del staging, {Validas} a cargar " +
                "(descartadas: {SinDatos} sin id o comentario, {SinFecha} sin fecha, {Duplicadas} duplicadas)",
                Hecho, lote.Leidas, lote.Opiniones.Count, lote.SinDatos, lote.SinFecha, lote.Duplicadas);

            // 2. Vaciar la tabla de hechos antes de cargar
            var eliminadas = await _repositorio.PrepararCargaAsync(ct);
            _logger.LogInformation("{Hecho}: {Eliminadas} filas anteriores eliminadas antes de la carga", Hecho, eliminadas);

            var resultado = new ResultadoCargaHechos
            {
                Leidas = lote.Leidas,
                Descartadas = lote.Descartadas,
                EliminadasAntes = eliminadas
            };

            // 3. Cargar cada opinión con el procedimiento almacenado
            foreach (var opinion in lote.Opiniones)
            {
                var r = await _repositorio.CargarOpinionAsync(opinion, ct);
                switch (r.Estado)
                {
                    case EstadoCarga.Insertado: resultado.Insertadas++; break;
                    case EstadoCarga.Existente: resultado.Existentes++; break;
                    default:
                        resultado.Rechazadas++;
                        _logger.LogWarning("{Hecho}: opinión {Id} rechazada: {Motivo}", Hecho, opinion.IdOrigen, r.Mensaje);
                        break;
                }
            }

            resultado.Milisegundos = reloj.ElapsedMilliseconds;
            return resultado;
        }
    }
}
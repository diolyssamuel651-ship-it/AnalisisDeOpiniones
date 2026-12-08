using AnalisisDeOpiniones.Data.Entidades.ApiService;
using AnalisisDeOpiniones.Data.Entidades.DataBase;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Cargadores
{
    // Calendario continuo desde la primera hasta la última fecha de las opiniones
    public class CargadorDimTiempo : CargadorDimensionBase<DateTime>
    {
        private readonly IStagingReader _staging;
        private readonly IDimensionesRepository _repositorio;

        public CargadorDimTiempo(IStagingReader staging, IDimensionesRepository repositorio,
                                 ILogger<CargadorDimTiempo> logger) : base(logger)
        {
            _staging = staging;
            _repositorio = repositorio;
        }

        public override string Dimension => "DIM_TIEMPO";

        protected override async Task<List<DateTime>> ObtenerFilasAsync(CancellationToken ct)
        {
            var resenas = await _staging.LeerUltimoAsync<Resena_web>("db_resenas_web", ct);
            var encuestas = await _staging.LeerUltimoAsync<Encuesta>("db_encuestas", ct);
            var comentarios = await _staging.LeerUltimoAsync<Comentario_api>("api_comentarios_sociales", ct);

            var fechas = resenas.Select(r => r.FECHA)
                .Concat(encuestas.Select(e => e.FECHA))
                .Concat(comentarios.Select(c => c.FECHA))
                .Where(f => f != default)
                .ToList();

            if (fechas.Count == 0) return new List<DateTime>();

            var inicio = fechas.Min().ToDateTime(TimeOnly.MinValue);
            var fin = fechas.Max().ToDateTime(TimeOnly.MinValue);
            var dias = (int)(fin - inicio).TotalDays + 1;

            return Enumerable.Range(0, dias).Select(d => inicio.AddDays(d)).ToList();
        }

        protected override Task<ResultadoProcedimiento> CargarFilaAsync(DateTime fecha, CancellationToken ct) =>
            _repositorio.CargarFechaAsync(fecha, ct);

        protected override string Describir(DateTime fecha) => fecha.ToString("yyyy-MM-dd");
    }
}
using AnalisisDeOpiniones.Data.Entidades.ApiService;
using AnalisisDeOpiniones.Data.Entidades.DataBase;
using AnalisisDeOpiniones.Data.Entidades.Dimensiones;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Cargadores
{
    // Un canal + subcanal por cada origen de las opiniones
    public class CargadorDimFuente : CargadorDimensionBase<DimFuente>
    {
        private readonly IStagingReader _staging;
        private readonly IDimensionesRepository _repositorio;

        public CargadorDimFuente(IStagingReader staging, IDimensionesRepository repositorio,
                                 ILogger<CargadorDimFuente> logger) : base(logger)
        {
            _staging = staging;
            _repositorio = repositorio;
        }

        public override string Dimension => "DIM_FUENTE";

        protected override async Task<List<DimFuente>> ObtenerFilasAsync(CancellationToken ct)
        {
            var resenas = await _staging.LeerUltimoAsync<Resena_web>("db_resenas_web", ct);
            var encuestas = await _staging.LeerUltimoAsync<Encuesta>("db_encuestas", ct);
            var comentarios = await _staging.LeerUltimoAsync<Comentario_api>("api_comentarios_sociales", ct);

            var fuentes = new List<DimFuente>();

            if (resenas.Count > 0)
                fuentes.Add(new DimFuente { Canal = "Web", Subcanal = "Sitio web", TipoOrigen = "Base de datos" });

            fuentes.AddRange(encuestas
                .Select(e => TextoODefecto(e.CANAL, "EncuestaInterna"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(s => new DimFuente { Canal = "Encuesta", Subcanal = s, TipoOrigen = "Base de datos" }));

            fuentes.AddRange(comentarios
                .Select(c => TextoODefecto(c.RED_SOCIAL, "Otra"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(s => new DimFuente { Canal = "Red Social", Subcanal = s, TipoOrigen = "API REST" }));

            return fuentes;
        }

        protected override Task<ResultadoProcedimiento> CargarFilaAsync(DimFuente fuente, CancellationToken ct) =>
            _repositorio.CargarFuenteAsync(fuente, ct);

        protected override string Describir(DimFuente f) => $"{f.Canal}/{f.Subcanal}";

        private static string TextoODefecto(string? texto, string defecto) =>
            string.IsNullOrWhiteSpace(texto) ? defecto : texto.Trim();
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AnalisisDeOpiniones.Data.Entidades.ApiService;
using AnalisisDeOpiniones.Data.Entidades.DataBase;
using AnalisisDeOpiniones.Data.Entidades.Hechos;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Transformadores
{
    // Une los 3 canales del staging en un solo formato
    // y deja pasar solo lo necesario para la tabla de hechos
    public class ConstructorOpiniones : IConstructorOpiniones
    {
        private readonly IStagingReader _staging;

        public ConstructorOpiniones(IStagingReader staging) => _staging = staging;

        public async Task<LoteOpiniones> ConstruirAsync(CancellationToken ct)
        {
            var resenas = await _staging.LeerUltimoAsync<Resena_web>("db_resenas_web", ct);
            var encuestas = await _staging.LeerUltimoAsync<Encuesta>("db_encuestas", ct);
            var comentarios = await _staging.LeerUltimoAsync<Comentario_api>("api_comentarios_sociales", ct);

            var todas = resenas.Where(r => r.ID_RESENA.HasValue).Select(DesdeResena)
                .Concat(encuestas.Select(DesdeEncuesta))
                .Concat(comentarios.Select(DesdeComentario))
                .ToList();

            int leidas = resenas.Count + encuestas.Count + comentarios.Count;
            int sinId = resenas.Count(r => !r.ID_RESENA.HasValue);

            var conComentario = todas.Where(o => !string.IsNullOrWhiteSpace(o.Comentario)).ToList();
            var conFecha = conComentario.Where(o => o.Fecha != default).ToList();

            // Una sola fila por id de origen
            var unicas = conFecha.GroupBy(o => o.IdOrigen).Select(g => g.First()).ToList();

            return new LoteOpiniones(
                unicas,
                leidas,
                SinDatos: todas.Count - conComentario.Count + sinId,
                SinFecha: conComentario.Count - conFecha.Count,
                Duplicadas: conFecha.Count - unicas.Count);
        }

        private static FactOpinion DesdeResena(Resena_web r) => new()
        {
            IdOrigen = $"W{r.ID_RESENA:D4}",
            Fecha = AFecha(r.FECHA),
            ProductoId = r.ID_PRODUCTO,
            ClienteId = r.ID_CLIENTE,
            Canal = "Web",
            Subcanal = "Sitio web",
            Comentario = r.COMENTARIO?.Trim() ?? string.Empty,
            Puntuacion = r.RATING
        };

        private static FactOpinion DesdeEncuesta(Encuesta e) => new()
        {
            IdOrigen = $"E{e.ID_ENCUESTA:D4}",
            Fecha = AFecha(e.FECHA),
            ProductoId = e.ID_PRODUCTO,
            ClienteId = e.ID_CLIENTE,
            Canal = "Encuesta",
            Subcanal = TextoODefecto(e.CANAL, "EncuestaInterna"),
            Comentario = e.COMENTARIO?.Trim() ?? string.Empty,
            Puntuacion = e.PUNTAJE,
            Clasificacion = e.CLASIFICACION?.Trim()
        };

        private static FactOpinion DesdeComentario(Comentario_api c) => new()
        {
            IdOrigen = $"T{c.ID_COMENTARIO:D4}",
            Fecha = AFecha(c.FECHA),
            ProductoId = c.ID_PRODUCTO,
            ClienteId = c.ID_CLIENTE,
            Canal = "Red Social",
            Subcanal = TextoODefecto(c.RED_SOCIAL, "Otra"),
            Comentario = c.COMENTARIO?.Trim() ?? string.Empty
        };

        private static DateTime AFecha(DateOnly fecha) =>
            fecha == default ? default : fecha.ToDateTime(TimeOnly.MinValue);

        private static string TextoODefecto(string? texto, string defecto) =>
            string.IsNullOrWhiteSpace(texto) ? defecto : texto.Trim();
    }
}
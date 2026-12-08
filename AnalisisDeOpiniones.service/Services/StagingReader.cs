using System.Text.Json;
using AnalisisDeOpiniones.Data.Configuracion;
using AnalisisDeOpiniones.service.Interfaces;
using Microsoft.Extensions.Options;

namespace AnalisisDeOpiniones.service.Services
{
    // Lee el archivo JSON más reciente que dejó la extracción en Staging
    public class StagingReader : IStagingReader
    {
        private readonly string _carpeta;
        private readonly ILogger<StagingReader> _logger;

        public StagingReader(IOptions<EtlOptions> options, ILogger<StagingReader> logger)
        {
            _carpeta = Path.Combine(AppContext.BaseDirectory, options.Value.Staging.Carpeta);
            _logger = logger;
        }

        public async Task<List<T>> LeerUltimoAsync<T>(string nombre, CancellationToken ct)
        {
            if (!Directory.Exists(_carpeta))
            {
                _logger.LogWarning("No existe la carpeta de Staging: {Carpeta}", _carpeta);
                return new List<T>();
            }

            var ruta = Directory.GetFiles(_carpeta, $"{nombre}_*.json")
                                .OrderByDescending(f => f)
                                .FirstOrDefault();

            if (ruta is null)
            {
                _logger.LogWarning("No hay archivos de Staging para {Nombre}", nombre);
                return new List<T>();
            }

            await using var archivo = File.OpenRead(ruta);
            var datos = await JsonSerializer.DeserializeAsync<List<T>>(archivo, cancellationToken: ct);
            return datos ?? new List<T>();
        }
    }
}
using AnalisisDeOpiniones.Data.Configuracion;
using AnalisisDeOpiniones.Data.Configuracion;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.Data.Persistence.Repositories.Dw;
using AnalisisDeOpiniones.service.Cargadores;
using AnalisisDeOpiniones.service.Extractores;
using AnalisisDeOpiniones.service.Extractores;
using AnalisisDeOpiniones.service.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Diagnostics;
using System.Diagnostics;
using AnalisisDeOpiniones.Data.Configuracion;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;
using Microsoft.Extensions.Options;

namespace AnalisisDeOpiniones.service
{
    public class Worker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly EtlOptions _options;
        private readonly ILogger<Worker> _logger;

        public Worker(IServiceScopeFactory scopeFactory, IHostApplicationLifetime lifetime,
                      IOptions<EtlOptions> options, ILogger<Worker> logger)
        {
            _scopeFactory = scopeFactory;
            _lifetime = lifetime;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await EjecutarExtraccionAsync(stoppingToken);
                await EjecutarCargaDimensionesAsync(stoppingToken);
                await EjecutarCargaHechosAsync(stoppingToken);

                if (_options.IntervaloMinutos <= 0)
                {
                    _logger.LogInformation("Ejecución única completada. Deteniendo el servicio.");
                    _lifetime.StopApplication();
                    break;
                }

                await Task.Delay(TimeSpan.FromMinutes(_options.IntervaloMinutos), stoppingToken);
            }
        }

        // ---------- 1. Extracción ----------
        private async Task EjecutarExtraccionAsync(CancellationToken ct)
        {
            _logger.LogInformation("Inicio de la extracción: {Hora}", DateTimeOffset.Now);
            var reloj = Stopwatch.StartNew();

            using var scope = _scopeFactory.CreateScope();
            var extractores = scope.ServiceProvider.GetServices<IExtractor>();

            // Todas las fuentes se extraen en paralelo
            var resultados = await Task.WhenAll(extractores.Select(e => EjecutarExtractorAsync(e, ct)));

            reloj.Stop();
            _logger.LogInformation("Extracción finalizada en {Ms} ms. Total de registros: {Total}",
                reloj.ElapsedMilliseconds, resultados.Sum());
        }

        private async Task<int> EjecutarExtractorAsync(IExtractor extractor, CancellationToken ct)
        {
            var reloj = Stopwatch.StartNew();
            try
            {
                var cantidad = await extractor.ExtraerAsync(ct);
                _logger.LogInformation("[{Fuente}] {Cantidad} registros en {Ms} ms",
                    extractor.Fuente, cantidad, reloj.ElapsedMilliseconds);
                return cantidad;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Si una fuente falla, las demás continúan
                _logger.LogError(ex, "[{Fuente}] Error durante la extracción", extractor.Fuente);
                return 0;
            }
        }

        // ---------- 2. Carga de dimensiones ----------
        private async Task EjecutarCargaDimensionesAsync(CancellationToken ct)
        {
            _logger.LogInformation("Inicio de la carga de dimensiones: {Hora}", DateTimeOffset.Now);
            var reloj = Stopwatch.StartNew();

            using var scope = _scopeFactory.CreateScope();
            var repositorio = scope.ServiceProvider.GetRequiredService<IDimensionesRepository>();
            var cargadores = scope.ServiceProvider.GetServices<ICargadorDimension>();

            try
            {
                // Sentimientos y filas -1 (desconocido)
                await repositorio.InicializarAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error al inicializar las dimensiones");
                return;
            }

            int insertadas = 0, actualizadas = 0, rechazadas = 0;

            // En orden, una dimensión detrás de otra
            foreach (var cargador in cargadores)
            {
                try
                {
                    var r = await cargador.CargarAsync(ct);
                    insertadas += r.Insertadas;
                    actualizadas += r.Actualizadas;
                    rechazadas += r.Rechazadas;

                    _logger.LogInformation(
                        "[{Dimension}] Procesadas: {Procesadas}, insertadas: {Insertadas}, actualizadas: {Actualizadas}, " +
                        "existentes: {Existentes}, rechazadas: {Rechazadas} en {Ms} ms",
                        r.Dimension, r.Procesadas, r.Insertadas, r.Actualizadas, r.Existentes, r.Rechazadas, r.Milisegundos);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // Si una dimensión falla, las demás se cargan igual
                    _logger.LogError(ex, "[{Dimension}] Error durante la carga", cargador.Dimension);
                }
            }

            _logger.LogInformation(
                "Carga de dimensiones finalizada en {Ms} ms. Insertadas: {Insertadas}, actualizadas: {Actualizadas}, rechazadas: {Rechazadas}",
                reloj.ElapsedMilliseconds, insertadas, actualizadas, rechazadas);
        }

        // ---------- 3. Carga de hechos ----------
        private async Task EjecutarCargaHechosAsync(CancellationToken ct)
        {
            _logger.LogInformation("Inicio de la carga de hechos: {Hora}", DateTimeOffset.Now);

            using var scope = _scopeFactory.CreateScope();
            var cargadores = scope.ServiceProvider.GetServices<ICargadorHechos>();

            foreach (var cargador in cargadores)
            {
                try
                {
                    var r = await cargador.CargarAsync(ct);
                    _logger.LogInformation(
                        "[{Hecho}] Leídas: {Leidas}, descartadas: {Descartadas}, eliminadas antes: {Eliminadas}, " +
                        "insertadas: {Insertadas}, existentes: {Existentes}, rechazadas: {Rechazadas} en {Ms} ms",
                        cargador.Hecho, r.Leidas, r.Descartadas, r.EliminadasAntes,
                        r.Insertadas, r.Existentes, r.Rechazadas, r.Milisegundos);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[{Hecho}] Error durante la carga de hechos", cargador.Hecho);
                }
            }

            _logger.LogInformation("Carga de hechos finalizada.");
        }
    }
}

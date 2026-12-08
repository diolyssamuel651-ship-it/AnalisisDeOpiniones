using AnalisisDeOpiniones.Data.Entidades.Csv;
using AnalisisDeOpiniones.Data.Entidades.Dimensiones;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Cargadores
{
    public class CargadorDimCliente : CargadorDimensionBase<DimCliente>
    {
        private readonly IStagingReader _staging;
        private readonly IDimensionesRepository _repositorio;

        public CargadorDimCliente(IStagingReader staging, IDimensionesRepository repositorio,
                                  ILogger<CargadorDimCliente> logger) : base(logger)
        {
            _staging = staging;
            _repositorio = repositorio;
        }

        public override string Dimension => "DIM_CLIENTE";

        protected override async Task<List<DimCliente>> ObtenerFilasAsync(CancellationToken ct)
        {
            var clientes = await _staging.LeerUltimoAsync<Cliente_csv>("csv_clientes", ct);

            // País, ciudad y rango de edad no vienen en la fuente: el procedimiento pone "No disponible"
            return clientes
                .GroupBy(c => c.IdCliente)
                .Select(g => g.First())
                .Select(c => new DimCliente
                {
                    ClienteId = c.IdCliente,
                    Nombre = c.Nombre.Trim(),
                    Email = c.Email.Trim().ToLowerInvariant()
                })
                .ToList();
        }

        protected override Task<ResultadoProcedimiento> CargarFilaAsync(DimCliente cliente, CancellationToken ct) =>
            _repositorio.CargarClienteAsync(cliente, ct);

        protected override string Describir(DimCliente c) => $"cliente {c.ClienteId}";
    }
}
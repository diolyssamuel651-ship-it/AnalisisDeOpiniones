using System.Globalization;
using AnalisisDeOpiniones.Data.Entidades.Csv;
using AnalisisDeOpiniones.Data.Entidades.Dimensiones;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.service.Interfaces;

namespace AnalisisDeOpiniones.service.Cargadores
{
    public class CargadorDimProducto : CargadorDimensionBase<DimProducto>
    {
        private static readonly CultureInfo Cultura = new("es-DO");

        private readonly IStagingReader _staging;
        private readonly IDimensionesRepository _repositorio;

        public CargadorDimProducto(IStagingReader staging, IDimensionesRepository repositorio,
                                   ILogger<CargadorDimProducto> logger) : base(logger)
        {
            _staging = staging;
            _repositorio = repositorio;
        }

        public override string Dimension => "DIM_PRODUCTO";

        protected override async Task<List<DimProducto>> ObtenerFilasAsync(CancellationToken ct)
        {
            var productos = await _staging.LeerUltimoAsync<Producto_csv>("csv_productos", ct);

            return productos
                .GroupBy(p => p.IdProducto)
                .Select(g => g.First())
                .Select(p => new DimProducto
                {
                    ProductoId = p.IdProducto,
                    Nombre = p.Nombre.Trim(),
                    Categoria = NormalizarCategoria(p.Categoría)
                })
                .ToList();
        }

        protected override Task<ResultadoProcedimiento> CargarFilaAsync(DimProducto producto, CancellationToken ct) =>
            _repositorio.CargarProductoAsync(producto, ct);

        protected override string Describir(DimProducto p) => $"producto {p.ProductoId}";

        // "electrónica" -> "Electrónica"
        private static string NormalizarCategoria(string? categoria)
        {
            if (string.IsNullOrWhiteSpace(categoria)) return "Sin categoría";
            var texto = categoria.Trim().ToLower(Cultura);
            return char.ToUpper(texto[0], Cultura) + texto[1..];
        }
    }
}

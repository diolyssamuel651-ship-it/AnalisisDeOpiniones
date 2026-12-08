using System.Data;
using AnalisisDeOpiniones.Data.Entidades.Dimensiones;
using AnalisisDeOpiniones.Data.Entidades.Resultados;
using AnalisisDeOpiniones.Data.Interfaces;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;

namespace AnalisisDeOpiniones.Data.Persistence.Repositories.Dw
{
    public class DimensionesRepository : IDimensionesRepository
    {
        private readonly string _connectionString;

        public DimensionesRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DataWarehouse")
                ?? throw new InvalidOperationException("Falta la cadena de conexión 'DataWarehouse'.");
        }

        public async Task InicializarAsync(CancellationToken ct)
        {
            await using var conexion = new OracleConnection(_connectionString);
            await conexion.OpenAsync(ct);

            await using var comando = new OracleCommand("SP_INICIALIZAR_DIMENSIONES", conexion)
            {
                CommandType = CommandType.StoredProcedure
            };
            await comando.ExecuteNonQueryAsync(ct);
        }

        public Task<ResultadoProcedimiento> CargarProductoAsync(DimProducto p, CancellationToken ct) =>
            EjecutarAsync("SP_CARGAR_DIM_PRODUCTO_FILA", c =>
            {
                c.Parameters.Add("p_producto_id", OracleDbType.Int32).Value = p.ProductoId;
                c.Parameters.Add("p_nombre", OracleDbType.Varchar2).Value = p.Nombre;
                c.Parameters.Add("p_categoria", OracleDbType.Varchar2).Value = p.Categoria;
            }, ct);

        public Task<ResultadoProcedimiento> CargarClienteAsync(DimCliente cl, CancellationToken ct) =>
            EjecutarAsync("SP_CARGAR_DIM_CLIENTE_FILA", c =>
            {
                c.Parameters.Add("p_cliente_id", OracleDbType.Int32).Value = cl.ClienteId;
                c.Parameters.Add("p_nombre", OracleDbType.Varchar2).Value = cl.Nombre;
                c.Parameters.Add("p_email", OracleDbType.Varchar2).Value = Valor(cl.Email);
                c.Parameters.Add("p_tipo_cliente", OracleDbType.Varchar2).Value = Valor(cl.TipoCliente);
                c.Parameters.Add("p_pais", OracleDbType.Varchar2).Value = Valor(cl.Pais);
                c.Parameters.Add("p_ciudad", OracleDbType.Varchar2).Value = Valor(cl.Ciudad);
                c.Parameters.Add("p_rango_edad", OracleDbType.Varchar2).Value = Valor(cl.RangoEdad);
            }, ct);

        public Task<ResultadoProcedimiento> CargarFuenteAsync(DimFuente f, CancellationToken ct) =>
            EjecutarAsync("SP_CARGAR_DIM_FUENTE_FILA", c =>
            {
                c.Parameters.Add("p_canal", OracleDbType.Varchar2).Value = f.Canal;
                c.Parameters.Add("p_subcanal", OracleDbType.Varchar2).Value = f.Subcanal;
                c.Parameters.Add("p_tipo_origen", OracleDbType.Varchar2).Value = f.TipoOrigen;
            }, ct);

        public Task<ResultadoProcedimiento> CargarFechaAsync(DateTime fecha, CancellationToken ct) =>
            EjecutarAsync("SP_CARGAR_DIM_TIEMPO_FILA", c =>
            {
                c.Parameters.Add("p_fecha", OracleDbType.Date).Value = fecha.Date;
            }, ct);

        // Ejecuta un procedimiento de carga y lee su parámetro de salida p_resultado
        private async Task<ResultadoProcedimiento> EjecutarAsync(string procedimiento,
            Action<OracleCommand> agregarParametros, CancellationToken ct)
        {
            await using var conexion = new OracleConnection(_connectionString);
            await conexion.OpenAsync(ct);

            await using var comando = new OracleCommand(procedimiento, conexion)
            {
                CommandType = CommandType.StoredProcedure,
                BindByName = true
            };
            agregarParametros(comando);

            var resultado = comando.Parameters.Add("p_resultado", OracleDbType.Varchar2, 20);
            resultado.Direction = ParameterDirection.Output;

            try
            {
                await comando.ExecuteNonQueryAsync(ct);
                return ResultadoProcedimiento.Desde(resultado.Value?.ToString());
            }
            catch (OracleException ex) when (ex.Number is >= 20000 and <= 20999)
            {
                // Validaciones lanzadas con RAISE_APPLICATION_ERROR
                return ResultadoProcedimiento.Rechazo(ex.Message);
            }
        }

        private static object Valor(string? texto) =>
            string.IsNullOrWhiteSpace(texto) ? DBNull.Value : texto;
    }
}
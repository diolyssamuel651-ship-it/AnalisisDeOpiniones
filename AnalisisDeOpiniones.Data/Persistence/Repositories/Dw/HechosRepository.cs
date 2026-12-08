using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using AnalisisDeOpiniones.Data.Entidades.Hechos;
using AnalisisDeOpiniones.Data.Interfaces;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;

namespace AnalisisDeOpiniones.Data.Persistence.Repositories.Dw
{
    public class HechosRepository : IHechosRepository
    {
        private readonly string _connectionString;

        public HechosRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DataWarehouse")
                ?? throw new InvalidOperationException("Falta la cadena de conexión 'DataWarehouse'.");
        }

        public async Task<int> PrepararCargaAsync(CancellationToken ct)
        {
            await using var conexion = new OracleConnection(_connectionString);
            await conexion.OpenAsync(ct);

            await using var comando = CrearComando(conexion, "SP_PREPARAR_CARGA_FACT");
            var eliminadas = comando.Parameters.Add("p_filas_eliminadas", OracleDbType.Int32, ParameterDirection.Output);

            await comando.ExecuteNonQueryAsync(ct);
            return Convert.ToInt32(eliminadas.Value?.ToString() ?? "0");
        }

        public async Task<ResultadoHecho> CargarOpinionAsync(FactOpinion o, CancellationToken ct)
        {
            await using var conexion = new OracleConnection(_connectionString);
            await conexion.OpenAsync(ct);

            await using var comando = CrearComando(conexion, "SP_CARGAR_FACT_OPINION_FILA");
            comando.Parameters.Add("p_id_origen", OracleDbType.Varchar2).Value = o.IdOrigen;
            comando.Parameters.Add("p_fecha", OracleDbType.Date).Value = o.Fecha;
            comando.Parameters.Add("p_producto_id", OracleDbType.Int32).Value = Valor(o.ProductoId);
            comando.Parameters.Add("p_cliente_id", OracleDbType.Int32).Value = Valor(o.ClienteId);
            comando.Parameters.Add("p_canal", OracleDbType.Varchar2).Value = o.Canal;
            comando.Parameters.Add("p_subcanal", OracleDbType.Varchar2).Value = o.Subcanal;
            comando.Parameters.Add("p_comentario", OracleDbType.Varchar2).Value = o.Comentario;
            comando.Parameters.Add("p_puntuacion", OracleDbType.Int32).Value = Valor(o.Puntuacion);
            comando.Parameters.Add("p_clasificacion", OracleDbType.Varchar2).Value = Valor(o.Clasificacion);
            var resultado = comando.Parameters.Add("p_resultado", OracleDbType.Varchar2, 20);
            resultado.Direction = ParameterDirection.Output;

            try
            {
                await comando.ExecuteNonQueryAsync(ct);
                return ResultadoHecho.Desde(resultado.Value?.ToString());
            }
            catch (OracleException ex) when (ex.Number is >= 20000 and <= 20999)
            {
                // Errores de validación lanzados por el procedimiento
                return ResultadoHecho.Rechazo(ex.Message);
            }
        }

        private static OracleCommand CrearComando(OracleConnection conexion, string procedimiento) =>
            new(procedimiento, conexion) { CommandType = CommandType.StoredProcedure, BindByName = true };

        private static object Valor(object? valor) => valor ?? DBNull.Value;
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace AnalisisDeOpiniones.Data.Entidades.Resultados
{
    // Respuesta de un procedimiento almacenado (parámetro p_resultado)
    public record ResultadoProcedimiento(EstadoCarga Estado, string? Mensaje = null)
    {
        public bool Exitoso => Estado != EstadoCarga.Rechazado;

        public static ResultadoProcedimiento Desde(string? resultado) => resultado switch
        {
            "INSERTADO" => new(EstadoCarga.Insertado),
            "ACTUALIZADO" => new(EstadoCarga.Actualizado),
            "EXISTENTE" => new(EstadoCarga.Existente),
            _ => new(EstadoCarga.Rechazado, $"Resultado inesperado: {resultado}")
        };

        public static ResultadoProcedimiento Rechazo(string mensaje) => new(EstadoCarga.Rechazado, mensaje);
    }
}

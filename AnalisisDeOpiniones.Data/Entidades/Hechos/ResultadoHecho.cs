using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AnalisisDeOpiniones.Data.Entidades.Resultados;

namespace AnalisisDeOpiniones.Data.Entidades.Hechos
{
    public record ResultadoHecho(EstadoCarga Estado, string? Mensaje = null)
    {
        public static ResultadoHecho Desde(string? resultado) => resultado switch
        {
            "INSERTADO" => new(EstadoCarga.Insertado),
            "EXISTENTE" => new(EstadoCarga.Existente),
            _ => new(EstadoCarga.Rechazado, $"Resultado inesperado: {resultado}")
        };

        public static ResultadoHecho Rechazo(string mensaje) => new(EstadoCarga.Rechazado, mensaje);
    }
}
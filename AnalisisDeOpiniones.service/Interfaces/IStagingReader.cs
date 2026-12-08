using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnalisisDeOpiniones.service.Interfaces
{
    public interface IStagingReader
    {
        Task<List<T>> LeerUltimoAsync<T>(string nombre, CancellationToken ct);
    }
}
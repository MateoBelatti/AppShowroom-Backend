using System.Collections.Generic;
using System.Threading.Tasks;
using biblioteca.dtos.metricas;

namespace Services.Services.metricas
{
    public interface IMetricasService
    {
        Task<ResumenMetricasDto> GetResumenAsync(string? mes);
        Task<IReadOnlyList<VentasMensualesDto>> GetVentasMensualesAsync(int meses);
        Task<IReadOnlyList<TopProductoDto>> GetTopProductosAsync(string? mes, int limite);
        Task<IReadOnlyList<VentaPorCategoriaDto>> GetVentasPorCategoriaAsync(string? mes);
        Task<SeedMetricasDto> SeedAsync(bool forzar);
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using biblioteca.dtos.metricas;

namespace Repository
{
    public interface IMetricasRepository
    {
        Task<(decimal Total, int Cantidad)> ObtenerVentasAsync(DateTime desdeUtc, DateTime hastaUtc);
        Task<IReadOnlyList<VentasMensualesDto>> ObtenerVentasMensualesAsync(
            IReadOnlyList<(string Mes, DateTime DesdeUtc, DateTime HastaUtc)> rangos);
        Task<IReadOnlyList<TopProductoDto>> ObtenerTopProductosAsync(DateTime desdeUtc, DateTime hastaUtc, int limite);
        Task<IReadOnlyList<VentaPorCategoriaDto>> ObtenerVentasPorCategoriaAsync(DateTime desdeUtc, DateTime hastaUtc);
        Task<int> ContarPedidosPendientesAsync();
        Task<int> ContarStockCriticoAsync(int umbral);
        Task<(int Creados, string Mensaje)> SeedAsync(
            IReadOnlyList<(int Anio, int Mes)> meses, string marcador, bool forzar);
    }
}

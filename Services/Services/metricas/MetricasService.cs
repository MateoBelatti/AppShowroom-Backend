using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using biblioteca.dtos.metricas;
using biblioteca.Errors;
using Repository;

namespace Services.Services.metricas
{
    public class MetricasService : IMetricasService
    {
        public const int UmbralStockCritico = 5;
        private const int MaxMeses = 12;
        private const int MaxLimite = 20;
        private const int MesesSeed = 6;
        private const string MarcadorSeed = "[SEED-METRICAS]";

        private readonly IMetricasRepository _metricasRepository;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;

        public MetricasService(
            IMetricasRepository metricasRepository,
            ICurrentUser currentUser,
            TimeProvider timeProvider)
        {
            _metricasRepository = metricasRepository;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        // Argentina usa UTC-3 fijo, sin horario de verano.
        private DateTime AhoraArgentina => _timeProvider.GetUtcNow().UtcDateTime.AddHours(-3);

        private void ValidarAdmin(string origen)
        {
            if (_currentUser.EsAdmin) return;
            throw new AppException("No tenés permiso para acceder a las métricas.", 403, origen);
        }

        private static (int Anio, int Mes) ParseMes(string? mes, string origen, DateTime ahoraArgentina)
        {
            if (string.IsNullOrWhiteSpace(mes))
            {
                return (ahoraArgentina.Year, ahoraArgentina.Month);
            }

            if (!DateTime.TryParseExact(
                    mes.Trim(), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ||
                fecha.Year < 2 || fecha.Year > 9998)
            {
                throw new AppException(
                    "El mes debe tener el formato yyyy-MM (por ejemplo, 2026-11).", 400, origen);
            }

            return (fecha.Year, fecha.Month);
        }

        private static string FormatoMes(int anio, int mes) => $"{anio:D4}-{mes:D2}";

        // Argentina usa UTC-3 fijo, sin horario de verano: medianza local = 03:00 UTC.
        public static (DateTime Desde, DateTime Hasta) ObtenerRangoUtc(int anio, int mes)
        {
            var primerDia = new DateTime(anio, mes, 1, 0, 0, 0, DateTimeKind.Utc);
            return (
                DateTime.SpecifyKind(primerDia.AddHours(3), DateTimeKind.Utc),
                DateTime.SpecifyKind(primerDia.AddMonths(1).AddHours(3), DateTimeKind.Utc));
        }

        private static IReadOnlyList<(int Anio, int Mes)> ObtenerMesesRecientes(int cantidad, DateTime ahoraArgentina)
        {
            var actual = new DateTime(ahoraArgentina.Year, ahoraArgentina.Month, 1);
            var resultado = new List<(int Anio, int Mes)>(cantidad);

            for (var i = cantidad - 1; i >= 0; i--)
            {
                var mes = actual.AddMonths(-i);
                resultado.Add((mes.Year, mes.Month));
            }

            return resultado;
        }

        public async Task<ResumenMetricasDto> GetResumenAsync(string? mes)
        {
            const string origen = "MetricasService.GetResumenAsync";
            ValidarAdmin(origen);

            var (anio, mesNumero) = ParseMes(mes, origen, AhoraArgentina);
            var (desde, hasta) = ObtenerRangoUtc(anio, mesNumero);

            var anioAnterior = mesNumero == 1 ? anio - 1 : anio;
            var mesAnterior = mesNumero == 1 ? 12 : mesNumero - 1;
            (decimal Total, int Cantidad) anterior = (0m, 0);

            var actual = await _metricasRepository.ObtenerVentasAsync(desde, hasta);
            if (anioAnterior >= 1)
            {
                var (desdeAnterior, hastaAnterior) = ObtenerRangoUtc(anioAnterior, mesAnterior);
                anterior = await _metricasRepository.ObtenerVentasAsync(desdeAnterior, hastaAnterior);
            }

            // Las consultas comparten el DbContext del scope: se ejecutan una por una.
            var pendientes = await _metricasRepository.ContarPedidosPendientesAsync();
            var stock = await _metricasRepository.ContarStockCriticoAsync(UmbralStockCritico);

            decimal? variacion = anterior.Total == 0
                ? null
                : Math.Round(
                    (actual.Total - anterior.Total) / anterior.Total * 100m,
                    1,
                    MidpointRounding.AwayFromZero);

            var ticket = actual.Cantidad == 0
                ? 0m
                : Math.Round(actual.Total / actual.Cantidad, 2, MidpointRounding.AwayFromZero);

            return new ResumenMetricasDto
            {
                Mes = FormatoMes(anio, mesNumero),
                VentasTotal = actual.Total,
                VentasMesAnterior = anterior.Total,
                VariacionPorcentaje = variacion,
                CantidadPedidos = actual.Cantidad,
                TicketPromedio = ticket,
                PedidosPendientes = pendientes,
                StockCritico = stock
            };
        }

        public async Task<IReadOnlyList<VentasMensualesDto>> GetVentasMensualesAsync(int meses)
        {
            const string origen = "MetricasService.GetVentasMensualesAsync";
            ValidarAdmin(origen);

            var cantidad = Math.Clamp(meses, 1, MaxMeses);
            var rangos = new List<(string Mes, DateTime DesdeUtc, DateTime HastaUtc)>(cantidad);

            foreach (var (anio, mes) in ObtenerMesesRecientes(cantidad, AhoraArgentina))
            {
                var (desde, hasta) = ObtenerRangoUtc(anio, mes);
                rangos.Add((FormatoMes(anio, mes), desde, hasta));
            }

            return await _metricasRepository.ObtenerVentasMensualesAsync(rangos);
        }

        public async Task<IReadOnlyList<TopProductoDto>> GetTopProductosAsync(string? mes, int limite)
        {
            const string origen = "MetricasService.GetTopProductosAsync";
            ValidarAdmin(origen);

            var (anio, mesNumero) = ParseMes(mes, origen, AhoraArgentina);
            var (desde, hasta) = ObtenerRangoUtc(anio, mesNumero);
            var tope = Math.Clamp(limite, 1, MaxLimite);

            return await _metricasRepository.ObtenerTopProductosAsync(desde, hasta, tope);
        }

        public async Task<IReadOnlyList<VentaPorCategoriaDto>> GetVentasPorCategoriaAsync(string? mes)
        {
            const string origen = "MetricasService.GetVentasPorCategoriaAsync";
            ValidarAdmin(origen);

            var (anio, mesNumero) = ParseMes(mes, origen, AhoraArgentina);
            var (desde, hasta) = ObtenerRangoUtc(anio, mesNumero);

            return await _metricasRepository.ObtenerVentasPorCategoriaAsync(desde, hasta);
        }

        public async Task<SeedMetricasDto> SeedAsync(bool forzar)
        {
            const string origen = "MetricasService.SeedAsync";
            ValidarAdmin(origen);

            var meses = ObtenerMesesRecientes(MesesSeed, AhoraArgentina);
            var (creados, mensaje) = await _metricasRepository.SeedAsync(meses, MarcadorSeed, forzar);

            return new SeedMetricasDto
            {
                Creados = creados,
                Desde = FormatoMes(meses[0].Anio, meses[0].Mes),
                Hasta = FormatoMes(meses[^1].Anio, meses[^1].Mes),
                Mensaje = mensaje
            };
        }
    }
}

using biblioteca.dtos.metricas;
using biblioteca.Errors;
using Moq;
using Repository;
using Services;
using Services.Services.metricas;
using Xunit;

namespace AppShowroom.Tests.Services;

public class MetricasServiceTests
{
    private static readonly DateTimeOffset RelojPorDefecto =
        new(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

    private sealed class RelojFijo : TimeProvider
    {
        private readonly DateTimeOffset _ahora;

        public RelojFijo(DateTimeOffset ahora) => _ahora = ahora;

        public override DateTimeOffset GetUtcNow() => _ahora;
    }

    private static MetricasService CrearService(
        Mock<IMetricasRepository>? metricas = null,
        bool esAdmin = true,
        DateTimeOffset? ahora = null)
    {
        metricas ??= new Mock<IMetricasRepository>();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.EsAdmin).Returns(esAdmin);

        return new MetricasService(metricas.Object, currentUser.Object, new RelojFijo(ahora ?? RelojPorDefecto));
    }

    private static void ConfigurarVentas(
        Mock<IMetricasRepository> metricas, int anio, int mes, decimal total, int cantidad)
    {
        var (desde, hasta) = MetricasService.ObtenerRangoUtc(anio, mes);
        metricas.Setup(r => r.ObtenerVentasAsync(desde, hasta)).ReturnsAsync((total, cantidad));
    }

    private static void ConfigurarVentasMensuales(Mock<IMetricasRepository> metricas)
    {
        metricas
            .Setup(r => r.ObtenerVentasMensualesAsync(
                It.IsAny<IReadOnlyList<(string Mes, DateTime DesdeUtc, DateTime HastaUtc)>>()))
            .Returns((IReadOnlyList<(string Mes, DateTime DesdeUtc, DateTime HastaUtc)> rangos) =>
                Task.FromResult<IReadOnlyList<VentasMensualesDto>>(
                    rangos.Select(r => new VentasMensualesDto
                    {
                        Mes = r.Mes,
                        Total = 0m,
                        CantidadPedidos = 0
                    }).ToList()));
    }

    [Fact]
    public async Task Resumen_MesAnteriorEnCero_DevuelveVariacionNull()
    {
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentas(metricas, 2026, 11, 120000m, 3);
        ConfigurarVentas(metricas, 2026, 10, 0m, 0);
        var service = CrearService(metricas);

        var resumen = await service.GetResumenAsync("2026-11");

        Assert.Null(resumen.VariacionPorcentaje);
        Assert.Equal(0m, resumen.VentasMesAnterior);
        Assert.Equal(120000m, resumen.VentasTotal);
        Assert.Equal(3, resumen.CantidadPedidos);
        Assert.Equal(40000m, resumen.TicketPromedio);
    }

    [Fact]
    public async Task Resumen_CalculaVariacionYRedondea()
    {
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentas(metricas, 2026, 11, 193600m, 5);
        ConfigurarVentas(metricas, 2026, 10, 117500m, 4);
        var service = CrearService(metricas);

        var resumen = await service.GetResumenAsync("2026-11");

        Assert.Equal(117500m, resumen.VentasMesAnterior);
        Assert.Equal(64.8m, resumen.VariacionPorcentaje);
        Assert.Equal(38720m, resumen.TicketPromedio);
    }

    [Fact]
    public async Task Resumen_TicketPromedio_RedondeaADosDecimales()
    {
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentas(metricas, 2026, 11, 100m, 3);
        ConfigurarVentas(metricas, 2026, 10, 50m, 1);
        var service = CrearService(metricas);

        var resumen = await service.GetResumenAsync("2026-11");

        Assert.Equal(33.33m, resumen.TicketPromedio);
    }

    [Fact]
    public async Task Resumen_SinPedidos_TicketEnCero()
    {
        var metricas = new Mock<IMetricasRepository>();
        var service = CrearService(metricas);

        var resumen = await service.GetResumenAsync("2026-11");

        Assert.Equal(0m, resumen.TicketPromedio);
        Assert.Null(resumen.VariacionPorcentaje);
    }

    [Fact]
    public async Task Resumen_Enero_ComparaConDiciembreDelAnioAnterior()
    {
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentas(metricas, 2026, 1, 1000m, 1);
        ConfigurarVentas(metricas, 2025, 12, 500m, 1);
        var service = CrearService(metricas);

        var resumen = await service.GetResumenAsync("2026-01");

        Assert.Equal("2026-01", resumen.Mes);
        Assert.Equal(500m, resumen.VentasMesAnterior);
        Assert.Equal(100m, resumen.VariacionPorcentaje);

        var (dicDesde, dicHasta) = MetricasService.ObtenerRangoUtc(2025, 12);
        metricas.Verify(r => r.ObtenerVentasAsync(dicDesde, dicHasta), Times.Once);
    }

    [Fact]
    public async Task Resumen_UsaElRangoDelMesPedido()
    {
        var metricas = new Mock<IMetricasRepository>();
        var service = CrearService(metricas);

        await service.GetResumenAsync("2026-11");

        var (desde, hasta) = MetricasService.ObtenerRangoUtc(2026, 11);
        metricas.Verify(r => r.ObtenerVentasAsync(desde, hasta), Times.Once);
    }

    [Fact]
    public async Task Resumen_SinMes_UsaElMesActualEnArgentina()
    {
        var service = CrearService(ahora: new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));

        var resumen = await service.GetResumenAsync(null);

        Assert.Equal("2026-11", resumen.Mes);
    }

    [Fact]
    public async Task Resumen_BordeHorario_22hsDel30DeNoviembreCaeEnNoviembre()
    {
        // 2026-12-01T02:00Z = 30/11 23:00 en Argentina (UTC-3)
        var service = CrearService(ahora: new DateTimeOffset(2026, 12, 1, 2, 0, 0, TimeSpan.Zero));

        var resumen = await service.GetResumenAsync(null);

        Assert.Equal("2026-11", resumen.Mes);
    }

    [Theory]
    [InlineData("2026-13")]
    [InlineData("2026/11")]
    [InlineData("abc")]
    [InlineData("0001-05")]
    [InlineData("9999-05")]
    public async Task Resumen_MesInvalido_Lanza400(string mes)
    {
        var service = CrearService();

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetResumenAsync(mes));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Resumen_SinRolAdmin_Lanza403()
    {
        var metricas = new Mock<IMetricasRepository>();
        var service = CrearService(metricas, esAdmin: false);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetResumenAsync("2026-11"));

        Assert.Equal(403, ex.StatusCode);
        metricas.Verify(r => r.ObtenerVentasAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task VentasMensuales_SinRolAdmin_Lanza403()
    {
        var metricas = new Mock<IMetricasRepository>();
        var service = CrearService(metricas, esAdmin: false);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetVentasMensualesAsync(6));

        Assert.Equal(403, ex.StatusCode);
        metricas.Verify(
            r => r.ObtenerVentasMensualesAsync(
                It.IsAny<IReadOnlyList<(string Mes, DateTime DesdeUtc, DateTime HastaUtc)>>()),
            Times.Never);
    }

    [Fact]
    public void RangoUtc_Noviembre_EmpiezaEnMedianocheArgentina()
    {
        var (desde, hasta) = MetricasService.ObtenerRangoUtc(2026, 11);

        Assert.Equal(new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc), desde);
        Assert.Equal(new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc), hasta);
        Assert.Equal(DateTimeKind.Utc, desde.Kind);
        Assert.Equal(DateTimeKind.Utc, hasta.Kind);
    }

    [Fact]
    public void RangoUtc_PedidoDeLas22Del30DeNoviembre_CaeEnNoviembre()
    {
        var (desde, hasta) = MetricasService.ObtenerRangoUtc(2026, 11);

        // 2026-12-01T01:00Z = 30/11 22:00 en Argentina
        var pedido = new DateTime(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc);

        Assert.True(pedido >= desde && pedido < hasta);
    }

    [Fact]
    public void RangoUtc_Diciembre_CruzaAlAnioSiguiente()
    {
        var (desde, hasta) = MetricasService.ObtenerRangoUtc(2026, 12);

        Assert.Equal(new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc), desde);
        Assert.Equal(new DateTime(2027, 1, 1, 3, 0, 0, DateTimeKind.Utc), hasta);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(13, 12)]
    [InlineData(6, 6)]
    public async Task VentasMensuales_MesesSeAcota(int meses, int esperados)
    {
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentasMensuales(metricas);
        var service = CrearService(metricas);

        var resultado = await service.GetVentasMensualesAsync(meses);

        Assert.Equal(esperados, resultado.Count);
    }

    [Fact]
    public async Task VentasMensuales_IncluyeMesesSinVentas()
    {
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentasMensuales(metricas);
        var service = CrearService(metricas);

        var resultado = await service.GetVentasMensualesAsync(6);

        Assert.Equal(6, resultado.Count);
        Assert.All(resultado, fila => Assert.Equal(0m, fila.Total));
        Assert.Equal(
            new[] { "2026-06", "2026-07", "2026-08", "2026-09", "2026-10", "2026-11" },
            resultado.Select(r => r.Mes));
    }

    [Fact]
    public async Task VentasMensuales_LaVentanaTerminaEnElMesActualDeArgentina()
    {
        // 2026-12-01T02:00Z sigue siendo 30/11 en Argentina
        var metricas = new Mock<IMetricasRepository>();
        ConfigurarVentasMensuales(metricas);
        var service = CrearService(metricas, ahora: new DateTimeOffset(2026, 12, 1, 2, 0, 0, TimeSpan.Zero));

        var resultado = await service.GetVentasMensualesAsync(6);

        Assert.Equal("2026-11", resultado[^1].Mes);
        Assert.Equal("2026-06", resultado[0].Mes);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(50, 20)]
    [InlineData(5, 5)]
    public async Task TopProductos_LimiteSeAcota(int limite, int esperado)
    {
        var metricas = new Mock<IMetricasRepository>();
        metricas
            .Setup(r => r.ObtenerTopProductosAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>()))
            .ReturnsAsync(new List<TopProductoDto>());
        var service = CrearService(metricas);

        await service.GetTopProductosAsync("2026-11", limite);

        metricas.Verify(
            r => r.ObtenerTopProductosAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), esperado),
            Times.Once);
    }

    [Fact]
    public async Task Seed_UsaSeisMesesYDevuelveElRango()
    {
        IReadOnlyList<(int Anio, int Mes)>? mesesRecibidos = null;
        var metricas = new Mock<IMetricasRepository>();
        metricas
            .Setup(r => r.SeedAsync(It.IsAny<IReadOnlyList<(int Anio, int Mes)>>(), It.IsAny<string>(), false))
            .Callback<IReadOnlyList<(int Anio, int Mes)>, string, bool>((meses, _, _) => mesesRecibidos = meses)
            .ReturnsAsync((6, "ok"));
        var service = CrearService(metricas);

        var resultado = await service.SeedAsync(false);

        Assert.Equal(6, resultado.Creados);
        Assert.Equal("2026-06", resultado.Desde);
        Assert.Equal("2026-11", resultado.Hasta);
        Assert.NotNull(mesesRecibidos);
        Assert.Equal(6, mesesRecibidos!.Count);
        Assert.Equal((2026, 6), mesesRecibidos[0]);
        Assert.Equal((2026, 11), mesesRecibidos[^1]);
    }
}

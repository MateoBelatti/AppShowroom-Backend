using System.Threading.Tasks;
using biblioteca.dtos.metricas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Services.Services.metricas;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class metricasController : ControllerBase
    {
        private readonly IMetricasService _metricasService;
        private readonly IHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        public metricasController(
            IMetricasService metricasService,
            IHostEnvironment environment,
            IConfiguration configuration)
        {
            _metricasService = metricasService;
            _environment = environment;
            _configuration = configuration;
        }

        // GET: /api/metricas/resumen?mes=2026-11
        [HttpGet("resumen")]
        public async Task<IActionResult> GetResumen([FromQuery] string? mes)
        {
            return Ok(await _metricasService.GetResumenAsync(mes));
        }

        // GET: /api/metricas/ventas-mensuales?meses=6
        [HttpGet("ventas-mensuales")]
        public async Task<IActionResult> GetVentasMensuales([FromQuery] int meses = 6)
        {
            return Ok(await _metricasService.GetVentasMensualesAsync(meses));
        }

        // GET: /api/metricas/top-productos?mes=2026-11&limite=5
        [HttpGet("top-productos")]
        public async Task<IActionResult> GetTopProductos([FromQuery] string? mes, [FromQuery] int limite = 5)
        {
            return Ok(await _metricasService.GetTopProductosAsync(mes, limite));
        }

        // GET: /api/metricas/ventas-por-categoria?mes=2026-11
        [HttpGet("ventas-por-categoria")]
        public async Task<IActionResult> GetVentasPorCategoria([FromQuery] string? mes)
        {
            return Ok(await _metricasService.GetVentasPorCategoriaAsync(mes));
        }

        // POST: /api/metricas/seed?forzar=false — solo Development con DB local.
        [HttpPost("seed")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Seed([FromQuery] bool forzar = false)
        {
            if (!_environment.IsDevelopment() || !EsBaseLocal())
            {
                return NotFound();
            }

            return Ok(await _metricasService.SeedAsync(forzar));
        }

        private bool EsBaseLocal()
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            NpgsqlConnectionStringBuilder builder;
            try
            {
                builder = new NpgsqlConnectionStringBuilder(connectionString);
            }
            catch
            {
                return false;
            }

            return builder.Host is "localhost" or "127.0.0.1" or "::1";
        }
    }
}

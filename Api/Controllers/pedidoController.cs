using System;
using System.Threading.Tasks;
using biblioteca.dtos.pedido;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Services.pedido;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class pedidoController : ControllerBase
    {
        private readonly IPedidoService _pedidoService;

        public pedidoController(IPedidoService pedidoService)
        {
            _pedidoService = pedidoService;
        }

        // POST: /api/pedido/checkout
        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout()
        {
            var pedido = await _pedidoService.CheckoutAsync();
            return Ok(pedido);
        }

        // GET: /api/pedido/mis-pedidos
        [HttpGet("mis-pedidos")]
        public async Task<IActionResult> GetMisPedidos()
        {
            var pedidos = await _pedidoService.GetMisPedidosAsync();
            return Ok(pedidos);
        }

        // GET: /api/pedido/mis-pedidos/5
        [HttpGet("mis-pedidos/{id:int}")]
        public async Task<IActionResult> GetMisPedido(int id)
        {
            var pedido = await _pedidoService.GetMisPedidoByIdAsync(id);
            return Ok(pedido);
        }

        // POST: /api/pedido/5/cancelar
        [HttpPost("{id:int}/cancelar")]
        public async Task<IActionResult> Cancelar(int id)
        {
            var pedido = await _pedidoService.CancelarPropioAsync(id);
            return Ok(pedido);
        }

        // GET: /api/pedido?estado=Confirmado&buscar=ana&pagina=1&pageSize=20
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? estado,
            [FromQuery] string? buscar,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] int pagina = 1,
            [FromQuery] int pageSize = 20)
        {
            var filtro = new PedidoFiltroDto
            {
                Estado = estado,
                Buscar = buscar,
                Desde = desde,
                Hasta = hasta,
                Pagina = pagina,
                PageSize = pageSize
            };

            var pedidos = await _pedidoService.GetPagedAsync(filtro);
            return Ok(pedidos);
        }

        // GET: /api/pedido/5
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetById(int id)
        {
            var pedido = await _pedidoService.GetByIdAsync(id);
            return Ok(pedido);
        }

        // PATCH: /api/pedido/5/estado
        [HttpPatch("{id:int}/estado")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] PedidoEstadoUpdateDto dto)
        {
            var pedido = await _pedidoService.CambiarEstadoAsync(id, dto);
            return Ok(pedido);
        }
    }
}

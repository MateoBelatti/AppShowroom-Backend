using System.Collections.Generic;
using System.Threading.Tasks;
using biblioteca.dtos.pedido;

namespace Services.Services.pedido
{
    public interface IPedidoService
    {
        Task<PedidoClienteDto> CheckoutAsync();
        Task<IReadOnlyList<PedidoClienteDto>> GetMisPedidosAsync();
        Task<PedidoClienteDto> GetMisPedidoByIdAsync(int id);
        Task<PedidoDto> GetByIdAsync(int id);
        Task<PedidoListadoDto> GetPagedAsync(PedidoFiltroDto filtro);
        Task<PedidoDto> CambiarEstadoAsync(int id, PedidoEstadoUpdateDto dto);
        Task<PedidoClienteDto> CancelarPropioAsync(int id);
    }
}

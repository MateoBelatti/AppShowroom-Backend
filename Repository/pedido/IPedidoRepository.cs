using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using biblioteca.clases;
using biblioteca.dtos.pedido;

namespace Repository
{
    public interface IPedidoRepository
    {
        Task<Pedido?> GetByIdAsync(int id, bool incluirDetalles = false, bool incluirHistorial = false);
        Task<Carrito?> GetCarritoConProductosAsync(int usuarioId);
        Task<Pedido?> CheckoutAsync(int carritoId, int usuarioId, IReadOnlyList<PedidoItemCheckoutDto> items, DateTime fecha);
        Task<Pedido?> ActualizarEstadoAsync(Pedido pedido, PedidoEstadoHistorial historial, bool reponerStock);
        Task<(IReadOnlyList<Pedido> Items, int Total)> GetPagedAsync(PedidoFiltroDto filtro);
        Task<IReadOnlyList<Pedido>> GetByUsuarioAsync(int usuarioId, int limite);
        Task<Dictionary<biblioteca.types.EstadoPedido, int>> GetConteosPorEstadoAsync();
    }
}

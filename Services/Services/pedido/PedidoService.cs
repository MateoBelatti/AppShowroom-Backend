using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using biblioteca.clases;
using biblioteca.dtos.pedido;
using biblioteca.Errors;
using biblioteca.types;
using Repository;
using Services.Services.pedido;

namespace Services.Services.pedido
{
    public class PedidoService : IPedidoService
    {
        private static readonly Dictionary<EstadoPedido, EstadoPedido[]> TransicionesValidas = new()
        {
            [EstadoPedido.Pendiente] = new[] { EstadoPedido.Confirmado, EstadoPedido.Cancelado },
            [EstadoPedido.Confirmado] = new[] { EstadoPedido.EnProceso, EstadoPedido.Cancelado },
            [EstadoPedido.EnProceso] = new[] { EstadoPedido.Completado, EstadoPedido.Cancelado },
            [EstadoPedido.Completado] = new[] { EstadoPedido.Entregado },
            [EstadoPedido.Entregado] = Array.Empty<EstadoPedido>(),
            [EstadoPedido.Cancelado] = Array.Empty<EstadoPedido>()
        };

        private readonly IPedidoRepository _pedidoRepository;
        private readonly IMapper _mapper;
        private readonly ICurrentUser _currentUser;

        public PedidoService(IPedidoRepository pedidoRepository, IMapper mapper, ICurrentUser currentUser)
        {
            _pedidoRepository = pedidoRepository;
            _mapper = mapper;
            _currentUser = currentUser;
        }

        private void ValidarAdmin(string origen)
        {
            if (_currentUser.EsAdmin) return;
            throw new AppException("No tenés permiso para acceder a los pedidos.", 403, origen);
        }

        private static EstadoPedido ParseEstado(string valor, string origen)
        {
            if (Enum.TryParse<EstadoPedido>(valor, ignoreCase: true, out var estado) &&
                Enum.IsDefined(estado))
            {
                return estado;
            }

            throw new AppException("El estado indicado no es válido.", 400, origen);
        }

        private static void OcultarNotasInternas(IEnumerable<PedidoHistorialDto> historial)
        {
            foreach (var entrada in historial)
            {
                entrada.Nota = null;
            }
        }

        public async Task<PedidoClienteDto> CheckoutAsync()
        {
            const string origen = "PedidoService.CheckoutAsync";
            var usuarioId = _currentUser.UsuarioId;
            var carrito = await _pedidoRepository.GetCarritoConProductosAsync(usuarioId);

            if (carrito is null || carrito.Detalles.Count == 0)
            {
                throw new AppException("Tu carrito está vacío.", 400, origen);
            }

            var items = new List<PedidoItemCheckoutDto>();
            foreach (var detalle in carrito.Detalles)
            {
                var producto = detalle.Producto;
                if (producto is null || !producto.Activo)
                {
                    throw new AppException("Uno de los productos de tu carrito ya no está disponible.", 409, origen);
                }

                if (detalle.Cantidad < 1 || producto.Stock < detalle.Cantidad)
                {
                    throw new AppException($"No hay stock suficiente para {producto.Nombre}.", 409, origen);
                }

                items.Add(new PedidoItemCheckoutDto
                {
                    ProductoId = producto.Id,
                    NombreProducto = producto.Nombre,
                    ImagenProducto = producto.Imagen,
                    PrecioUnitario = producto.Precio,
                    Cantidad = detalle.Cantidad,
                    Subtotal = producto.Precio * detalle.Cantidad
                });
            }

            var pedido = await _pedidoRepository.CheckoutAsync(carrito.Id, usuarioId, items, DateTime.UtcNow);
            if (pedido is null)
            {
                throw new AppException("El stock cambió mientras confirmabas la compra. Revisá tu carrito e intentá de nuevo.", 409, origen);
            }

            var dto = _mapper.Map<PedidoClienteDto>(pedido);
            OcultarNotasInternas(dto.Historial);
            return dto;
        }

        public async Task<IReadOnlyList<PedidoClienteDto>> GetMisPedidosAsync()
        {
            var pedidos = await _pedidoRepository.GetByUsuarioAsync(_currentUser.UsuarioId, 50);
            var resultado = _mapper.Map<IReadOnlyList<PedidoClienteDto>>(pedidos);
            foreach (var pedido in resultado)
            {
                OcultarNotasInternas(pedido.Historial);
            }
            return resultado;
        }

        public async Task<PedidoClienteDto> GetMisPedidoByIdAsync(int id)
        {
            const string origen = "PedidoService.GetMisPedidoByIdAsync";
            var pedido = await _pedidoRepository.GetByIdAsync(id, incluirDetalles: true, incluirHistorial: true);

            if (pedido is null)
            {
                throw new AppException("No se encontró el pedido especificado.", 404, origen);
            }

            if (pedido.UsuarioId != _currentUser.UsuarioId)
            {
                throw new AppException("No tenés permiso para ver este pedido.", 403, origen);
            }

            var dto = _mapper.Map<PedidoClienteDto>(pedido);
            OcultarNotasInternas(dto.Historial);
            return dto;
        }

        public async Task<PedidoDto> GetByIdAsync(int id)
        {
            const string origen = "PedidoService.GetByIdAsync";
            ValidarAdmin(origen);

            var pedido = await _pedidoRepository.GetByIdAsync(id, incluirDetalles: true, incluirHistorial: true);
            if (pedido is null)
            {
                throw new AppException("No se encontró el pedido especificado.", 404, origen);
            }

            return _mapper.Map<PedidoDto>(pedido);
        }

        public async Task<PedidoListadoDto> GetPagedAsync(PedidoFiltroDto filtro)
        {
            ValidarAdmin("PedidoService.GetPagedAsync");

            var (pedidos, total) = await _pedidoRepository.GetPagedAsync(filtro);
            var conteos = await _pedidoRepository.GetConteosPorEstadoAsync();

            return new PedidoListadoDto
            {
                Items = _mapper.Map<List<PedidoDto>>(pedidos),
                Total = total,
                Pagina = Math.Max(filtro.Pagina, 1),
                PageSize = Math.Clamp(filtro.PageSize, 1, 100),
                ConteosPorEstado = conteos.ToDictionary(c => c.Key.ToString(), c => c.Value)
            };
        }

        public async Task<PedidoDto> CambiarEstadoAsync(int id, PedidoEstadoUpdateDto dto)
        {
            const string origen = "PedidoService.CambiarEstadoAsync";
            ValidarAdmin(origen);

            var nuevoEstado = ParseEstado(dto.Estado ?? string.Empty, origen);
            var pedido = await _pedidoRepository.GetByIdAsync(id, incluirDetalles: true, incluirHistorial: true);

            if (pedido is null)
            {
                throw new AppException("No se encontró el pedido especificado.", 404, origen);
            }

            if (pedido.Estado == nuevoEstado)
            {
                throw new AppException("El pedido ya se encuentra en ese estado.", 400, origen);
            }

            if (!TransicionesValidas[pedido.Estado].Contains(nuevoEstado))
            {
                throw new AppException(
                    $"No se puede pasar de {pedido.Estado} a {nuevoEstado}.", 400, origen);
            }

            var ahora = DateTime.UtcNow;
            var nota = dto.Nota?.Trim();
            var historial = new PedidoEstadoHistorial
            {
                PedidoId = id,
                Estado = nuevoEstado,
                Fecha = ahora,
                Actor = ActorPedido.Admin,
                UsuarioAdminId = _currentUser.UsuarioId,
                Nota = string.IsNullOrWhiteSpace(nota) ? null : nota
            };

            if (historial.Nota is not null)
            {
                pedido.Observaciones = historial.Nota;
            }

            var reponerStock = nuevoEstado == EstadoPedido.Cancelado &&
                (pedido.Estado == EstadoPedido.Confirmado || pedido.Estado == EstadoPedido.EnProceso);

            var actualizado = await _pedidoRepository.ActualizarEstadoAsync(pedido, historial, reponerStock);
            if (actualizado is null)
            {
                throw new AppException("No se encontró el pedido especificado.", 404, origen);
            }

            return _mapper.Map<PedidoDto>(actualizado);
        }

        public async Task<PedidoClienteDto> CancelarPropioAsync(int id)
        {
            const string origen = "PedidoService.CancelarPropioAsync";
            var pedido = await _pedidoRepository.GetByIdAsync(id, incluirDetalles: true, incluirHistorial: true);

            if (pedido is null)
            {
                throw new AppException("No se encontró el pedido especificado.", 404, origen);
            }

            if (pedido.UsuarioId != _currentUser.UsuarioId)
            {
                throw new AppException("No tenés permiso para cancelar este pedido.", 403, origen);
            }

            if (pedido.Estado != EstadoPedido.Pendiente)
            {
                throw new AppException("Solo podés cancelar pedidos que estén pendientes.", 400, origen);
            }

            var historial = new PedidoEstadoHistorial
            {
                PedidoId = id,
                Estado = EstadoPedido.Cancelado,
                Fecha = DateTime.UtcNow,
                Actor = ActorPedido.Cliente,
                Nota = "Cancelado por el cliente."
            };

            var actualizado = await _pedidoRepository.ActualizarEstadoAsync(pedido, historial, reponerStock: false);
            if (actualizado is null)
            {
                throw new AppException("No se encontró el pedido especificado.", 404, origen);
            }

            var dto = _mapper.Map<PedidoClienteDto>(actualizado);
            OcultarNotasInternas(dto.Historial);
            return dto;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using biblioteca;
using biblioteca.clases;
using biblioteca.dtos.pedido;
using biblioteca.types;
using Microsoft.EntityFrameworkCore;

namespace Repository
{
    public class PedidoRepository : IPedidoRepository
    {
        private readonly CanelaContext _context;

        public PedidoRepository(CanelaContext context)
        {
            _context = context;
        }

        public async Task<Pedido?> GetByIdAsync(int id, bool incluirDetalles = false, bool incluirHistorial = false)
        {
            IQueryable<Pedido> query = _context.Pedidos.Include(p => p.Usuario);

            if (incluirDetalles) query = query.Include(p => p.Detalles);
            if (incluirHistorial) query = query.Include(p => p.Historial);

            return await query.FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Carrito?> GetCarritoConProductosAsync(int usuarioId)
        {
            return await _context.Carritos
                .AsNoTracking()
                .Include(c => c.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(c => c.UsuarioID == usuarioId);
        }

        public async Task<Pedido?> CheckoutAsync(
            int carritoId,
            int usuarioId,
            IReadOnlyList<PedidoItemCheckoutDto> items,
            DateTime fecha)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // ExecuteUpdate con condición de stock: evita que dos requests concurrentes
            // descuenten el mismo producto por encima del disponible.
            foreach (var item in items)
            {
                var filasAfectadas = await _context.Productos
                    .Where(p => p.Id == item.ProductoId && p.Activo && p.Stock >= item.Cantidad)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Stock, p => p.Stock - item.Cantidad));

                if (filasAfectadas != 1)
                {
                    await transaction.RollbackAsync();
                    return null;
                }
            }

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == usuarioId);

            var pedido = new Pedido
            {
                UsuarioId = usuarioId,
                FechaCreacion = fecha,
                FechaActualizacion = fecha,
                Estado = EstadoPedido.Pendiente,
                Total = items.Sum(i => i.Subtotal),
                EmailContacto = usuario?.Email,
                TelefonoContacto = usuario?.Telefono,
                DireccionEntrega = usuario?.Direccion
            };

            foreach (var item in items)
            {
                pedido.Detalles.Add(new DetallePedido
                {
                    ProductoId = item.ProductoId,
                    NombreProducto = item.NombreProducto,
                    ImagenProducto = item.ImagenProducto,
                    PrecioUnitario = item.PrecioUnitario,
                    Cantidad = item.Cantidad,
                    Subtotal = item.Subtotal
                });
            }

            pedido.Historial.Add(new PedidoEstadoHistorial
            {
                Estado = EstadoPedido.Pendiente,
                Fecha = fecha,
                Actor = ActorPedido.Cliente
            });

            _context.Pedidos.Add(pedido);

            // Se vacía el carrito, pero no se borra: el front lo reutiliza.
            await _context.DetallesCarrito
                .Where(d => d.CarritoID == carritoId)
                .ExecuteDeleteAsync();

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await GetByIdAsync(pedido.Id, incluirDetalles: true, incluirHistorial: true);
        }

        public async Task<Pedido?> ActualizarEstadoAsync(
            Pedido pedido,
            PedidoEstadoHistorial historial,
            bool reponerStock)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            if (reponerStock)
            {
                foreach (var detalle in pedido.Detalles.Where(d => d.ProductoId.HasValue))
                {
                    var productoId = detalle.ProductoId!.Value;
                    var cantidad = detalle.Cantidad;

                    await _context.Productos
                        .Where(p => p.Id == productoId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Stock, p => p.Stock + cantidad));
                }
            }

            pedido.Estado = historial.Estado;
            pedido.FechaActualizacion = historial.Fecha;
            pedido.Historial.Add(historial);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await GetByIdAsync(pedido.Id, incluirDetalles: true, incluirHistorial: true);
        }

        public async Task<(IReadOnlyList<Pedido> Items, int Total)> GetPagedAsync(PedidoFiltroDto filtro)
        {
            var query = _context.Pedidos
                .Include(p => p.Usuario)
                .Include(p => p.Detalles)
                .Include(p => p.Historial)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filtro.Estado) &&
                Enum.TryParse<EstadoPedido>(filtro.Estado, ignoreCase: true, out var estado))
            {
                query = query.Where(p => p.Estado == estado);
            }

            var texto = filtro.Buscar?.Trim();
            if (!string.IsNullOrWhiteSpace(texto))
            {
                var sinNumeral = texto.Replace("#", string.Empty);
                var coincidesNumero = int.TryParse(sinNumeral, out var numero)
                    && sinNumeral.Length > 0;

                query = query.Where(p =>
                    p.Usuario!.Nombre.Contains(texto) ||
                    p.Usuario!.Email.Contains(texto) ||
                    (p.EmailContacto != null && p.EmailContacto.Contains(texto)) ||
                    (coincidesNumero && p.Id == numero));
            }

            if (filtro.Desde.HasValue)
            {
                var desde = filtro.Desde.Value.ToUniversalTime();
                query = query.Where(p => p.FechaCreacion >= desde);
            }

            if (filtro.Hasta.HasValue)
            {
                var hasta = filtro.Hasta.Value.ToUniversalTime().AddDays(1);
                query = query.Where(p => p.FechaCreacion < hasta);
            }

            var total = await query.CountAsync();
            var pagina = Math.Max(filtro.Pagina, 1);
            var pageSize = Math.Clamp(filtro.PageSize, 1, 100);

            var items = await query
                .OrderByDescending(p => p.FechaCreacion)
                .Skip((pagina - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<IReadOnlyList<Pedido>> GetByUsuarioAsync(int usuarioId, int limite)
        {
            return await _context.Pedidos
                .Include(p => p.Detalles)
                .Include(p => p.Historial)
                .Where(p => p.UsuarioId == usuarioId)
                .OrderByDescending(p => p.FechaCreacion)
                .Take(limite)
                .ToListAsync();
        }

        public async Task<Dictionary<EstadoPedido, int>> GetConteosPorEstadoAsync()
        {
            var filas = await _context.Pedidos
                .GroupBy(p => p.Estado)
                .Select(g => new { Estado = g.Key, Cantidad = g.Count() })
                .ToListAsync();

            return filas.ToDictionary(f => f.Estado, f => f.Cantidad);
        }
    }
}

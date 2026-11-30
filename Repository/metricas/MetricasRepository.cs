using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using biblioteca;
using biblioteca.clases;
using biblioteca.dtos.metricas;
using biblioteca.types;
using Microsoft.EntityFrameworkCore;

namespace Repository
{
    public class MetricasRepository : IMetricasRepository
    {
        private readonly CanelaContext _context;

        public MetricasRepository(CanelaContext context)
        {
            _context = context;
        }

        public async Task<(decimal Total, int Cantidad)> ObtenerVentasAsync(DateTime desdeUtc, DateTime hastaUtc)
        {
            var query = _context.Pedidos
                .AsNoTracking()
                .Where(p => p.Estado != EstadoPedido.Cancelado &&
                            p.FechaCreacion >= desdeUtc &&
                            p.FechaCreacion < hastaUtc);

            // Agregados en la base, sin materializar pedidos. Las dos consultas se
            // ejecutan en orden porque comparten el DbContext del scope.
            var total = await query.SumAsync(p => (decimal?)p.Total) ?? 0m;
            var cantidad = await query.CountAsync();

            return (total, cantidad);
        }

        public async Task<IReadOnlyList<VentasMensualesDto>> ObtenerVentasMensualesAsync(
            IReadOnlyList<(string Mes, DateTime DesdeUtc, DateTime HastaUtc)> rangos)
        {
            var resultado = new List<VentasMensualesDto>(rangos.Count);

            // Un agregado por mes: la suma y el conteo se hacen en la base,
            // no se traen los pedidos a memoria.
            foreach (var (mes, desdeUtc, hastaUtc) in rangos)
            {
                var (total, cantidad) = await ObtenerVentasAsync(desdeUtc, hastaUtc);
                resultado.Add(new VentasMensualesDto
                {
                    Mes = mes,
                    Total = total,
                    CantidadPedidos = cantidad
                });
            }

            return resultado;
        }

        public async Task<IReadOnlyList<TopProductoDto>> ObtenerTopProductosAsync(
            DateTime desdeUtc, DateTime hastaUtc, int limite)
        {
            var query =
                from detalle in _context.DetallesPedido.AsNoTracking()
                join pedido in _context.Pedidos.AsNoTracking() on detalle.PedidoId equals pedido.Id
                where pedido.Estado != EstadoPedido.Cancelado &&
                      pedido.FechaCreacion >= desdeUtc &&
                      pedido.FechaCreacion < hastaUtc
                group detalle by new { detalle.ProductoId, detalle.NombreProducto } into g
                select new TopProductoDto
                {
                    ProductoId = g.Key.ProductoId ?? 0,
                    Nombre = g.Key.NombreProducto,
                    Unidades = g.Sum(d => d.Cantidad),
                    Ingresos = g.Sum(d => d.Subtotal)
                };

            return await query
                .OrderByDescending(x => x.Ingresos)
                .ThenByDescending(x => x.Unidades)
                .ThenBy(x => x.Nombre)
                .Take(limite)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<VentaPorCategoriaDto>> ObtenerVentasPorCategoriaAsync(
            DateTime desdeUtc, DateTime hastaUtc)
        {
            // Un producto en dos categorías aporta a ambas (la suma puede superar el total).
            var query =
                from detalle in _context.DetallesPedido.AsNoTracking()
                join pedido in _context.Pedidos.AsNoTracking() on detalle.PedidoId equals pedido.Id
                join producto in _context.Productos.AsNoTracking() on detalle.ProductoId equals producto.Id
                where pedido.Estado != EstadoPedido.Cancelado &&
                      pedido.FechaCreacion >= desdeUtc &&
                      pedido.FechaCreacion < hastaUtc
                from categoria in producto.Categorias
                group new { detalle, categoria } by new { categoria.Id, categoria.Nombre } into g
                select new VentaPorCategoriaDto
                {
                    CategoriaId = g.Key.Id,
                    Nombre = g.Key.Nombre,
                    Unidades = g.Sum(x => x.detalle.Cantidad),
                    Ingresos = g.Sum(x => x.detalle.Subtotal)
                };

            return await query
                .OrderByDescending(x => x.Ingresos)
                .ThenBy(x => x.Nombre)
                .ToListAsync();
        }

        public async Task<int> ContarPedidosPendientesAsync()
        {
            return await _context.Pedidos
                .AsNoTracking()
                .CountAsync(p => p.Estado == EstadoPedido.Pendiente);
        }

        public async Task<int> ContarStockCriticoAsync(int umbral)
        {
            return await _context.Productos
                .AsNoTracking()
                .CountAsync(p => p.Activo && p.Stock <= umbral);
        }

        public async Task<(int Creados, string Mensaje)> SeedAsync(
            IReadOnlyList<(int Anio, int Mes)> meses, string marcador, bool forzar)
        {
            var existentes = await _context.Pedidos
                .AsNoTracking()
                .CountAsync(p => p.Observaciones == marcador);

            if (existentes > 0 && !forzar)
            {
                return (0, "Ya hay datos de prueba; usá ?forzar=true para regenerarlos.");
            }

            var productos = await _context.Productos
                .AsNoTracking()
                .Where(p => p.Activo)
                .ToListAsync();
            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .ToListAsync();

            if (productos.Count == 0 || usuarios.Count == 0)
            {
                return (0, "Necesitás al menos un producto activo y un usuario para generar datos de prueba.");
            }

            if (existentes > 0)
            {
                await _context.Pedidos
                    .Where(p => p.Observaciones == marcador)
                    .ExecuteDeleteAsync();
            }

            var random = new Random(20261130);
            var estados = new[]
            {
                EstadoPedido.Pendiente,
                EstadoPedido.Confirmado,
                EstadoPedido.Confirmado,
                EstadoPedido.EnProceso,
                EstadoPedido.Completado,
                EstadoPedido.Completado,
                EstadoPedido.Entregado,
                EstadoPedido.Cancelado
            };

            var creados = 0;
            foreach (var (anio, mes) in meses)
            {
                var cantidadPedidos = random.Next(4, 9);
                for (var i = 0; i < cantidadPedidos; i++)
                {
                    var dia = random.Next(1, DateTime.DaysInMonth(anio, mes) + 1);
                    var local = new DateTime(
                        anio, mes, dia, random.Next(0, 24), random.Next(0, 60), 0, DateTimeKind.Unspecified);

                    // Hora de Argentina = UTC-3 fijo: UTC = local + 3 h.
                    var fechaUtc = DateTime.SpecifyKind(local.AddHours(3), DateTimeKind.Utc);
                    var usuario = usuarios[random.Next(usuarios.Count)];

                    var pedido = new Pedido
                    {
                        UsuarioId = usuario.Id,
                        FechaCreacion = fechaUtc,
                        FechaActualizacion = fechaUtc,
                        Estado = estados[random.Next(estados.Length)],
                        Observaciones = marcador,
                        EmailContacto = usuario.Email,
                        TelefonoContacto = usuario.Telefono,
                        DireccionEntrega = usuario.Direccion
                    };

                    var maxItems = Math.Min(3, productos.Count);
                    var cantidadItems = random.Next(1, maxItems + 1);
                    var elegidos = productos.OrderBy(_ => random.Next()).Take(cantidadItems);

                    foreach (var producto in elegidos)
                    {
                        var cantidad = random.Next(1, 4);
                        pedido.Detalles.Add(new DetallePedido
                        {
                            ProductoId = producto.Id,
                            NombreProducto = producto.Nombre,
                            ImagenProducto = producto.Imagen,
                            PrecioUnitario = producto.Precio,
                            Cantidad = cantidad,
                            Subtotal = producto.Precio * cantidad
                        });
                    }

                    pedido.Total = pedido.Detalles.Sum(d => d.Subtotal);
                    pedido.Historial.Add(new PedidoEstadoHistorial
                    {
                        Estado = pedido.Estado,
                        Fecha = fechaUtc,
                        Actor = ActorPedido.Cliente
                    });

                    _context.Pedidos.Add(pedido);
                    creados++;
                }
            }

            await _context.SaveChangesAsync();
            return (creados, $"Se generaron {creados} pedidos de prueba.");
        }
    }
}

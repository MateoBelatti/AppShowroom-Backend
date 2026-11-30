using AutoMapper;
using biblioteca.clases;
using biblioteca.dtos.pedido;
using biblioteca.Errors;
using biblioteca.mappers;
using biblioteca.types;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Repository;
using Services;
using Services.Services.pedido;
using Xunit;

namespace AppShowroom.Tests.Services;

public class PedidoServiceTests
{
    private static PedidoService CrearService(
        Mock<IPedidoRepository>? pedidos = null,
        int usuarioId = 1,
        bool esAdmin = false)
    {
        pedidos ??= new Mock<IPedidoRepository>();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UsuarioId).Returns(usuarioId);
        currentUser.SetupGet(u => u.EsAdmin).Returns(esAdmin);

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<PedidoProfile>(), NullLoggerFactory.Instance)
            .CreateMapper();

        return new PedidoService(pedidos.Object, mapper, currentUser.Object);
    }

    private static Carrito CarritoConProducto(int stock = 5, int cantidad = 2)
    {
        var producto = new Producto
        {
            Id = 5,
            Nombre = "Vela de lavanda",
            Imagen = "vela.png",
            Precio = 12.5m,
            Stock = stock,
            Activo = true
        };

        return new Carrito
        {
            Id = 10,
            UsuarioID = 1,
            Detalles = new HashSet<DetalleCarrito>
            {
                new DetalleCarrito { Id = 20, CarritoID = 10, ProductoID = 5, Cantidad = cantidad, Producto = producto }
            }
        };
    }

    [Fact]
    public async Task Checkout_CarritoVacio_Lanza400()
    {
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetCarritoConProductosAsync(1))
            .ReturnsAsync(new Carrito { Id = 10, UsuarioID = 1 });
        var service = CrearService(pedidos);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CheckoutAsync());

        Assert.Equal(400, ex.StatusCode);
        pedidos.Verify(r => r.CheckoutAsync(It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<IReadOnlyList<PedidoItemCheckoutDto>>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task Checkout_SinStockSuficiente_Lanza409()
    {
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetCarritoConProductosAsync(1))
            .ReturnsAsync(CarritoConProducto(stock: 1, cantidad: 2));
        var service = CrearService(pedidos);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CheckoutAsync());

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("Vela de lavanda", ex.Message);
    }

    [Fact]
    public async Task Checkout_GuardaSnapshotYCalculaTotal()
    {
        IReadOnlyList<PedidoItemCheckoutDto>? itemsEnviados = null;
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetCarritoConProductosAsync(1)).ReturnsAsync(CarritoConProducto());
        pedidos.Setup(r => r.CheckoutAsync(It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<IReadOnlyList<PedidoItemCheckoutDto>>(), It.IsAny<DateTime>()))
            .Callback<int, int, IReadOnlyList<PedidoItemCheckoutDto>, DateTime>(
                (_, _, items, _) => itemsEnviados = items)
            .ReturnsAsync(new Pedido
            {
                Id = 7,
                UsuarioId = 1,
                Estado = EstadoPedido.Pendiente,
                Total = 25m,
                FechaCreacion = DateTime.UtcNow,
                FechaActualizacion = DateTime.UtcNow
            });
        var service = CrearService(pedidos);

        var dto = await service.CheckoutAsync();

        Assert.NotNull(itemsEnviados);
        var item = Assert.Single(itemsEnviados!);
        Assert.Equal("Vela de lavanda", item.NombreProducto);
        Assert.Equal("vela.png", item.ImagenProducto);
        Assert.Equal(12.5m, item.PrecioUnitario);
        Assert.Equal(25m, item.Subtotal);
        Assert.Equal("#000007", dto.Numero);
    }

    [Fact]
    public async Task Checkout_NoExponeNotasInternas()
    {
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetCarritoConProductosAsync(1)).ReturnsAsync(CarritoConProducto());
        pedidos.Setup(r => r.CheckoutAsync(It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<IReadOnlyList<PedidoItemCheckoutDto>>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new Pedido
            {
                Id = 7,
                UsuarioId = 1,
                Estado = EstadoPedido.Pendiente,
                Total = 25m,
                FechaCreacion = DateTime.UtcNow,
                FechaActualizacion = DateTime.UtcNow,
                Historial = new HashSet<PedidoEstadoHistorial>
                {
                    new PedidoEstadoHistorial
                    {
                        Id = 1,
                        PedidoId = 7,
                        Estado = EstadoPedido.Pendiente,
                        Actor = ActorPedido.Cliente,
                        Nota = "Nota privada del admin",
                        Fecha = DateTime.UtcNow
                    }
                }
            });
        var service = CrearService(pedidos);

        var dto = await service.CheckoutAsync();

        Assert.All(dto.Historial, entrada => Assert.Null(entrada.Nota));
    }

    [Fact]
    public async Task CambiarEstado_TransicionInvalida_Lanza400()
    {
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetByIdAsync(7, true, true))
            .ReturnsAsync(new Pedido { Id = 7, UsuarioId = 1, Estado = EstadoPedido.Pendiente });
        var service = CrearService(pedidos, esAdmin: true);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CambiarEstadoAsync(7,
            new PedidoEstadoUpdateDto { Estado = "Entregado" }));

        Assert.Equal(400, ex.StatusCode);
        pedidos.Verify(r => r.ActualizarEstadoAsync(It.IsAny<Pedido>(),
            It.IsAny<PedidoEstadoHistorial>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task CambiarEstado_CancelarEnProceso_ReponeStock()
    {
        var reponerRecibido = false;
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetByIdAsync(7, true, true))
            .ReturnsAsync(new Pedido
            {
                Id = 7,
                UsuarioId = 1,
                Estado = EstadoPedido.EnProceso,
                Detalles = new HashSet<DetallePedido>
                {
                    new DetallePedido { Id = 1, PedidoId = 7, ProductoId = 5, Cantidad = 2 }
                }
            });
        pedidos.Setup(r => r.ActualizarEstadoAsync(It.IsAny<Pedido>(),
                It.IsAny<PedidoEstadoHistorial>(), It.IsAny<bool>()))
            .Callback<Pedido, PedidoEstadoHistorial, bool>((_, _, reponer) => reponerRecibido = reponer)
            .ReturnsAsync((Pedido p, PedidoEstadoHistorial h, bool _) => p);
        var service = CrearService(pedidos, esAdmin: true);

        await service.CambiarEstadoAsync(7, new PedidoEstadoUpdateDto
        {
            Estado = "Cancelado",
            Nota = "Sin stock para reponer"
        });

        Assert.True(reponerRecibido);
    }

    [Fact]
    public async Task CancelarPropio_PedidoDeOtroUsuario_Lanza403()
    {
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetByIdAsync(7, true, true))
            .ReturnsAsync(new Pedido { Id = 7, UsuarioId = 2, Estado = EstadoPedido.Pendiente });
        var service = CrearService(pedidos, usuarioId: 1);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CancelarPropioAsync(7));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task MisPedidos_NoExponenNotasInternas()
    {
        var pedidos = new Mock<IPedidoRepository>();
        pedidos.Setup(r => r.GetByUsuarioAsync(1, 50))
            .ReturnsAsync(new List<Pedido>
            {
                new Pedido
                {
                    Id = 7,
                    UsuarioId = 1,
                    Estado = EstadoPedido.Completado,
                    Historial = new HashSet<PedidoEstadoHistorial>
                    {
                        new PedidoEstadoHistorial
                        {
                            Id = 1,
                            PedidoId = 7,
                            Estado = EstadoPedido.Completado,
                            Actor = ActorPedido.Admin,
                            Nota = "Nota privada del admin",
                            Fecha = DateTime.UtcNow
                        }
                    }
                }
            });
        var service = CrearService(pedidos);

        var resultado = await service.GetMisPedidosAsync();

        var pedido = Assert.Single(resultado);
        Assert.Equal("Completado", pedido.Estado);
        Assert.All(pedido.Historial, entrada => Assert.Null(entrada.Nota));
    }
}

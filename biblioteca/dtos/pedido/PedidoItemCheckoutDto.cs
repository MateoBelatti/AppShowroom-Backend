namespace biblioteca.dtos.pedido
{
    // Snapshot que el Service le pasa al Repository para crear el pedido.
    public class PedidoItemCheckoutDto
    {
        public int ProductoId { get; set; }
        public string NombreProducto { get; set; } = string.Empty;
        public string ImagenProducto { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public int Cantidad { get; set; }
        public decimal Subtotal { get; set; }
    }
}

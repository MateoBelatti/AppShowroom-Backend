using System;
using System.Collections.Generic;

namespace biblioteca.dtos.pedido
{
    // Vista del cliente: nunca expone observaciones internas ni notas del historial.
    public class PedidoClienteDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaActualizacion { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public List<DetallePedidoDto> Detalles { get; set; } = new List<DetallePedidoDto>();
        public List<PedidoHistorialDto> Historial { get; set; } = new List<PedidoHistorialDto>();
    }
}

using System;
using System.Collections.Generic;

namespace biblioteca.dtos.pedido
{
    // Vista de admin: incluye observaciones, datos de contacto e historial completo.
    public class PedidoDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaActualizacion { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int UsuarioId { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public string EmailCliente { get; set; } = string.Empty;
        public string? TelefonoCliente { get; set; }
        public string? DireccionEntrega { get; set; }
        public string? Observaciones { get; set; }
        public List<DetallePedidoDto> Detalles { get; set; } = new List<DetallePedidoDto>();
        public List<PedidoHistorialDto> Historial { get; set; } = new List<PedidoHistorialDto>();
    }
}

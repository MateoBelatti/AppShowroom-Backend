using System;

namespace biblioteca.dtos.pedido
{
    public class PedidoHistorialDto
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string Actor { get; set; } = string.Empty;

        // Nota interna: se deja en null al mapear los DTOs del cliente.
        public string? Nota { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace biblioteca.clases
{
    [Table("Pedidos")]
    public class Pedido
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaActualizacion { get; set; }
        public types.EstadoPedido Estado { get; set; } = types.EstadoPedido.Pendiente;
        public decimal Total { get; set; }

        [StringLength(500)]
        public string? Observaciones { get; set; }

        // Snapshot del momento de la compra: si el cliente cambia sus datos después,
        // el historial del pedido no se altera. Para contactar se usa el dato actual.
        [StringLength(30)]
        public string? TelefonoContacto { get; set; }

        [StringLength(300)]
        public string? DireccionEntrega { get; set; }

        [StringLength(256)]
        public string? EmailContacto { get; set; }

        [ForeignKey("UsuarioId")]
        public virtual Usuario? Usuario { get; set; }

        public virtual ICollection<DetallePedido> Detalles { get; set; } = new HashSet<DetallePedido>();
        public virtual ICollection<PedidoEstadoHistorial> Historial { get; set; } = new HashSet<PedidoEstadoHistorial>();

        public Pedido() { }
    }
}

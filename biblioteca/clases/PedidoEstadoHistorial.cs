using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace biblioteca.clases
{
    [Table("PedidoEstadoHistorial")]
    public class PedidoEstadoHistorial
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int PedidoId { get; set; }
        public types.EstadoPedido Estado { get; set; }
        public DateTime Fecha { get; set; }
        public types.ActorPedido Actor { get; set; } = types.ActorPedido.Admin;
        public int? UsuarioAdminId { get; set; }

        [StringLength(500)]
        public string? Nota { get; set; }

        [ForeignKey("PedidoId")]
        public virtual Pedido? Pedido { get; set; }

        public PedidoEstadoHistorial() { }
    }
}

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace biblioteca.clases
{
    [Table("DetallePedido")]
    public class DetallePedido
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int PedidoId { get; set; }

        // Nullable para conservar el renglón aunque el producto se dé de baja.
        public int? ProductoId { get; set; }

        [StringLength(200)]
        public string NombreProducto { get; set; } = string.Empty;

        [StringLength(500)]
        public string ImagenProducto { get; set; } = string.Empty;

        public decimal PrecioUnitario { get; set; }
        public int Cantidad { get; set; }
        public decimal Subtotal { get; set; }

        [ForeignKey("PedidoId")]
        public virtual Pedido? Pedido { get; set; }

        [ForeignKey("ProductoId")]
        public virtual Producto? Producto { get; set; }

        public DetallePedido() { }
    }
}

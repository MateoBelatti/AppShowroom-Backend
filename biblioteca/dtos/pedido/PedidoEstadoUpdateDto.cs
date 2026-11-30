using System.ComponentModel.DataAnnotations;

namespace biblioteca.dtos.pedido
{
    public class PedidoEstadoUpdateDto
    {
        [Required]
        public string Estado { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Nota { get; set; }
    }
}

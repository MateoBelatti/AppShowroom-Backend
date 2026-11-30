using System;

namespace biblioteca.dtos.pedido
{
    public class PedidoFiltroDto
    {
        public string? Estado { get; set; }
        public string? Buscar { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public int Pagina { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}

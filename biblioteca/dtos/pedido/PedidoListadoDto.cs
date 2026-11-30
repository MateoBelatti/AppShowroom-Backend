using System.Collections.Generic;

namespace biblioteca.dtos.pedido
{
    public class PedidoListadoDto
    {
        public List<PedidoDto> Items { get; set; } = new List<PedidoDto>();
        public int Total { get; set; }
        public int Pagina { get; set; }
        public int PageSize { get; set; }

        // Conteos por estado para los filtros del panel.
        public Dictionary<string, int> ConteosPorEstado { get; set; } = new Dictionary<string, int>();
    }
}

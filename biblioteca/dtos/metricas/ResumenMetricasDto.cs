namespace biblioteca.dtos.metricas
{
    public class ResumenMetricasDto
    {
        public string Mes { get; set; } = string.Empty;
        public decimal VentasTotal { get; set; }
        public decimal VentasMesAnterior { get; set; }
        public decimal? VariacionPorcentaje { get; set; }
        public int CantidadPedidos { get; set; }
        public decimal TicketPromedio { get; set; }
        public int PedidosPendientes { get; set; }
        public int StockCritico { get; set; }
    }
}

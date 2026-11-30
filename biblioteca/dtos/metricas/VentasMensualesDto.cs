namespace biblioteca.dtos.metricas
{
    public class VentasMensualesDto
    {
        public string Mes { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int CantidadPedidos { get; set; }
    }
}

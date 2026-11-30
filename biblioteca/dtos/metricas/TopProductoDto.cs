namespace biblioteca.dtos.metricas
{
    public class TopProductoDto
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int Unidades { get; set; }
        public decimal Ingresos { get; set; }
    }
}

namespace biblioteca.dtos.metricas
{
    public class VentaPorCategoriaDto
    {
        public int CategoriaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int Unidades { get; set; }
        public decimal Ingresos { get; set; }
    }
}

namespace AnalisisDeOpiniones.service.Cargadores
{
    public class ResultadoCargaDimension
    {
        public string Dimension { get; set; } = string.Empty;
        public int Procesadas { get; set; }
        public int Insertadas { get; set; }
        public int Actualizadas { get; set; }
        public int Existentes { get; set; }
        public int Rechazadas { get; set; }
        public long Milisegundos { get; set; }
    }
}
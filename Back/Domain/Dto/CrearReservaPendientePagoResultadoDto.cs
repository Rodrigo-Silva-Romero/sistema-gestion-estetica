namespace Domain.Dto
{
    public class CrearReservaPendientePagoResultadoDto
    {
        public int SolicitudId { get; set; }
        public DateTime Fecha { get; set; }
        public TimeSpan HoraInicio { get; set; }
        public DateTime ExpiraUtc { get; set; }
        public double PrecioTotal { get; set; }
    }
}

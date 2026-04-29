namespace Domain.Models
{
    public class ReservaPendientePago
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public TimeSpan HoraInicio { get; set; }
        public TimeSpan HoraFin { get; set; }
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }
        public string? NombreCliente { get; set; }
        public string? ApellidoCliente { get; set; }
        public string? EmailCliente { get; set; }
        public string? CelularCliente { get; set; }
        public int ServicioId { get; set; }
        public Servicio? Servicio { get; set; }
        public double PrecioTotal { get; set; }
        public int? ReservaId { get; set; }
        public Reserva? Reserva { get; set; }
        public int? PorcentajeSeleccionado { get; set; }
        public string? PreferenceId { get; set; }
        public string? ExternalReference { get; set; }
        public string? PaymentId { get; set; }
        public string EstadoPago { get; set; } = "draft";
        public bool EsDemo { get; set; }
        public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
        public DateTime ExpiraUtc { get; set; }

        public bool EstaActiva(DateTime utcNow)
        {
            return ReservaId == null &&
                ExpiraUtc > utcNow &&
                !string.Equals(EstadoPago, "cancelled", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(EstadoPago, "expired", StringComparison.OrdinalIgnoreCase);
        }
    }
}

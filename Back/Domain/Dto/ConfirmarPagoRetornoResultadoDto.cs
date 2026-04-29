namespace Domain.Dto
{
    public class ConfirmarPagoRetornoResultadoDto
    {
        public int ReservaId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string NombreEstadoDePago { get; set; } = string.Empty;
        public string? PaymentId { get; set; }
        public string? PreferenceId { get; set; }
    }
}

namespace Domain.Dto
{
    public class ConfirmarPagoRetornoDto
    {
        public long? PaymentId { get; set; }
        public string? PreferenceId { get; set; }
        public string? ExternalReference { get; set; }
        public string? Status { get; set; }
        public bool Demo { get; set; }
    }
}

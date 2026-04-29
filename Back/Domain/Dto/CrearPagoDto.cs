using System.ComponentModel.DataAnnotations;

namespace Domain.Dto
{
    public class CrearPagoDto
    {
        [Range(1, int.MaxValue)]
        public int SolicitudId { get; set; }

        [Range(30, 100)]
        public int Porcentaje { get; set; }

        public string? CurrencyId { get; set; } = "UYU";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Dto
{
    public class CrearPreferenciaResultado
    {
        public int SolicitudId { get; set; }
        public string PreferenceId { get; set; } = default!;
        public string ExternalReference { get; set; } = default!;
        public string Status { get; set; } = "pending";
        public bool EsDemo { get; set; }
        public string? InitPoint { get; set; }
        public string? SandboxInitPoint { get; set; }
    }
}

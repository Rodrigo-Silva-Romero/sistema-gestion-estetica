using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Dto.FiltrosDto
{
    public class ReservaFiltroDto
    {
        public string? Nombrecliente { get; set; }
        public DateTime? Fecha { get; set; }
        public string? Nombreservicio { get; set; }
        public int? ClienteId { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }
}

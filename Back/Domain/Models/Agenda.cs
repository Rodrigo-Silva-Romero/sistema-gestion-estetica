namespace Domain.Models
{
    public class Agenda
    {
        public int AgendaId { get; set; }
        public DateTime Fecha { get; set; }
        public List<BloqueHorario> Bloques { get; set; } = new();

        public Agenda(DateTime fecha)
        {
            Fecha = fecha.Date;
            Bloques = GenerarBloquesPorDia(fecha.Date);
        }

        public Agenda()
        {
            Bloques = new List<BloqueHorario>();
        }

        public static List<BloqueHorario> GenerarBloquesPorDia(DateTime fecha)
        {
            List<BloqueHorario> bloquesManana;
            List<BloqueHorario> bloquesTarde;

            if (fecha.DayOfWeek == DayOfWeek.Saturday)
            {
                bloquesManana = GenerarBloques(new TimeSpan(9, 0, 0), new TimeSpan(13, 0, 0), 10);
                bloquesTarde = GenerarBloques(new TimeSpan(14, 0, 0), new TimeSpan(16, 0, 0), 10);
            }
            else
            {
                bloquesManana = GenerarBloques(new TimeSpan(8, 0, 0), new TimeSpan(13, 0, 0), 10);
                bloquesTarde = GenerarBloques(new TimeSpan(14, 0, 0), new TimeSpan(18, 0, 0), 10);
            }

            bloquesManana.AddRange(bloquesTarde);
            return bloquesManana;
        }

        private static List<BloqueHorario> GenerarBloques(TimeSpan desde, TimeSpan hasta, int duracionMinutos)
        {
            var bloques = new List<BloqueHorario>();
            TimeSpan actual = desde;

            while (actual < hasta)
            {
                TimeSpan siguiente = actual.Add(TimeSpan.FromMinutes(duracionMinutos));
                bloques.Add(new BloqueHorario
                {
                    HoraInicio = actual,
                    HoraFin = siguiente,
                    EstaDisponible = true
                });
                actual = siguiente;
            }

            return bloques;
        }

        public List<BloqueHorario> ObtenerBloquesAReservar(Reserva reserva)
        {
            return Bloques
                .Where(b => reserva.HoraInicio < b.HoraFin && reserva.HoraFin > b.HoraInicio)
                .ToList();
        }

        public void DesmarcarBloquesReservados(Reserva reserva)
        {
            foreach (var bloque in Bloques.Where(b => reserva.HoraInicio < b.HoraFin && reserva.HoraFin > b.HoraInicio))
            {
                bloque.EstaDisponible = true;
            }
        }

        public List<BloqueHorario> ObtenerDisponibles()
        {
            return Bloques.Where(b => b.EstaDisponible).ToList();
        }

        public bool EstaDisponible(TimeSpan inicio, TimeSpan fin)
        {
            return Bloques
                .Where(b => b.HoraInicio < fin && b.HoraFin > inicio)
                .All(b => b.EstaDisponible);
        }

        public static List<BloqueHorario> ObtenerBloquesInicioDisponibles(int duracionMinutos, List<BloqueHorario> bloques)
        {
            int bloquesNecesarios = duracionMinutos / 10;
            var bloquesDisponibles = new List<BloqueHorario>();

            for (int i = 0; i <= bloques.Count - bloquesNecesarios; i++)
            {
                var bloquesParaServicio = bloques.Skip(i).Take(bloquesNecesarios).ToList();

                if (bloquesParaServicio.All(b => b.EstaDisponible))
                {
                    bloquesDisponibles.Add(bloques[i]);
                }
            }

            return bloquesDisponibles;
        }

        public BloqueHorario? ObtenerBloqueHorario(TimeSpan horaInicio, TimeSpan horaFin)
        {
            return Bloques.FirstOrDefault(b => b.HoraInicio == horaInicio && b.HoraFin == horaFin);
        }

        public List<BloqueHorario> ObtenerBloquesHorario(TimeSpan horaInicio, TimeSpan horaFin)
        {
            return Bloques
                .Where(b => b.HoraFin > horaInicio && b.HoraInicio < horaFin)
                .ToList();
        }
    }
}

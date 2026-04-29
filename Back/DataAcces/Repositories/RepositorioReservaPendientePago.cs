using DataAcces.Interfaces;
using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DataAcces.Repositories
{
    public class RepositorioReservaPendientePago : RepositorioGeneral<ReservaPendientePago>, IRepositorioReservaPendientePago
    {
        public RepositorioReservaPendientePago(DbContext contexto)
        {
            Contexto = contexto;
        }

        public new ReservaPendientePago? GetById(int id)
        {
            return Contexto.Set<ReservaPendientePago>()
                .Include(r => r.Cliente)
                .Include(r => r.Servicio)
                .Include(r => r.Reserva)
                .FirstOrDefault(r => r.Id == id);
        }

        public ReservaPendientePago? ObtenerPorPreferenceId(string preferenceId)
        {
            return Contexto.Set<ReservaPendientePago>()
                .Include(r => r.Cliente)
                .Include(r => r.Servicio)
                .Include(r => r.Reserva)
                .FirstOrDefault(r => r.PreferenceId == preferenceId);
        }

        public ReservaPendientePago? ObtenerPorExternalReference(string externalReference)
        {
            return Contexto.Set<ReservaPendientePago>()
                .Include(r => r.Cliente)
                .Include(r => r.Servicio)
                .Include(r => r.Reserva)
                .FirstOrDefault(r => r.ExternalReference == externalReference);
        }

        public IEnumerable<ReservaPendientePago> ObtenerPorReservaId(int reservaId)
        {
            return Contexto.Set<ReservaPendientePago>()
                .Where(r => r.ReservaId == reservaId)
                .ToList();
        }

        public IEnumerable<ReservaPendientePago> ObtenerActivasPorFecha(DateTime fecha, DateTime utcNow)
        {
            return Contexto.Set<ReservaPendientePago>()
                .AsNoTracking()
                .Where(r => r.Fecha.Date == fecha.Date &&
                            r.ReservaId == null &&
                            r.ExpiraUtc > utcNow &&
                            r.EstadoPago != "cancelled" &&
                            r.EstadoPago != "expired")
                .ToList();
        }
    }
}

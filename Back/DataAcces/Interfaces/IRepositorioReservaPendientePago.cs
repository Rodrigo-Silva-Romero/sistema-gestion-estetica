using Domain.Models;

namespace DataAcces.Interfaces
{
    public interface IRepositorioReservaPendientePago
    {
        ReservaPendientePago Add(ReservaPendientePago entidad);
        void Update(ReservaPendientePago entidad);
        ReservaPendientePago? GetById(int id);
        ReservaPendientePago? ObtenerPorPreferenceId(string preferenceId);
        ReservaPendientePago? ObtenerPorExternalReference(string externalReference);
        IEnumerable<ReservaPendientePago> ObtenerPorReservaId(int reservaId);
        IEnumerable<ReservaPendientePago> ObtenerActivasPorFecha(DateTime fecha, DateTime utcNow);
    }
}

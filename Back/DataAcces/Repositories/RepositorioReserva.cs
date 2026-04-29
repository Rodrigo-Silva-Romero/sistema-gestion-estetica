using DataAcces.Interfaces;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAcces.Repositories
{
    public class RepositorioReserva: RepositorioGeneral<Reserva>, IRepositorioReserva
    {

        public RepositorioReserva(DbContext contexto)
        {
            Contexto = contexto;
        }

        public IEnumerable<Reserva> BuscarPorFecha(DateTime fecha)
        {
         

            return Contexto.Set<Reserva>().Include(r => r.Cliente).Include(r => r.Servicio).AsNoTracking().Where(r => r.Fecha.Date == fecha.Date).ToList();
        }

        public IEnumerable<Reserva> BuscarPorNombreCliente(string nombre)
        {
            return Contexto.Set<Reserva>()
                .Include(r => r.Cliente)
                .Include(r => r.Servicio)
                .AsNoTracking()
                .Where(r => (r.Cliente != null && r.Cliente.Nombre == nombre) || r.NombreCliente == nombre)
                .ToList();

        }

        public IEnumerable<Reserva> BuscarPorNombreServicio(string nombre)
        {
            return Contexto.Set<Reserva>().Include(r => r.Cliente).Include(r => r.Servicio).Where(r => r.Servicio != null && r.Servicio.Nombre == nombre).AsNoTracking().ToList();
            // return Contexto.Set<Reserva>().Include(r => r.Servicio).AsNoTracking().AsEnumerable().Where(c => c.ObtenerNombreServicio() == nombre).ToList();
        }

        public IEnumerable<Reserva> Filtrar(string? nombreCliente, string? nombreServicio, DateTime? fecha, int? clienteId)
        {
            return CrearQueryFiltrada(nombreCliente, nombreServicio, fecha, clienteId)
                .OrderBy(r => r.Fecha)
                .ThenBy(r => r.HoraInicio)
                .ToList();
        }

        public (IEnumerable<Reserva> reservas, int total) FiltrarPaginado(string? nombreCliente, string? nombreServicio, DateTime? fecha, int? clienteId, int page, int pageSize)
        {
            IQueryable<Reserva> query = CrearQueryFiltrada(nombreCliente, nombreServicio, fecha, clienteId)
                .OrderBy(r => r.Fecha)
                .ThenBy(r => r.HoraInicio);

            int total = query.Count();
            List<Reserva> reservas = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (reservas, total);
        }

        public IEnumerable<Reserva> BuscarPorClienteId(int clienteId)
        {
            DateTime hoy = DateTime.Today;

            return Contexto.Set<Reserva>().Include(r => r.Cliente).Include(r => r.Servicio).AsNoTracking().Where(r => r.ClienteId == clienteId && r.Fecha >= hoy).ToList();
        }
    

        public Reserva GetById(int id)
        {
            return Contexto.Set<Reserva>().Include(r => r.Cliente).Include(r => r.Servicio).FirstOrDefault(r => r.Id == id);
        }

        public IEnumerable<Reserva> GetAll()
        {
            return Contexto.Set<Reserva>().Include(r => r.Cliente).Include(r => r.Servicio).AsNoTracking().ToList();
        }

        public IEnumerable<Reserva> GetPorMesYAnio(int mes, int anio)
        {
            return Contexto.Set<Reserva>().Include(r => r.Servicio).Where(r => r.Fecha != null && r.Fecha.Month == mes && r.Fecha.Year == anio).ToList();
        }

        public IEnumerable<Reserva> GetPorAnio(int anio)
        {
            return Contexto.Set<Reserva>().Include(r => r.Servicio).Where(r => r.Fecha != null && r.Fecha.Year == anio).ToList();
        }

        //public IEnumerable<Reserva> ObtenerReservasConfirmadasEntre(DateTime desde, DateTime hasta)
        //{
        //    return Contexto.Set<Reserva>().Include(r => r.Servicio).Where(r =>r.Fecha.Add(r.HoraInicio) >= desde &&r.Fecha.Add(r.HoraInicio) <= hasta/* &&r.EstadoDePago == 1*/).ToList();
        //}//cuando tengamos hehco lo de pagos agregale que busque los que tengan el pago ya onfirmado?

        public IEnumerable<Reserva> ObtenerReservasConfirmadasEntre(DateTime desde, DateTime hasta)
        {
            return Contexto.Set<Reserva>()
                .Include(r => r.Servicio)
                .ToList() // traer los datos a memoria antes de usar DateTime.Add
                .Where(r =>
                    r.Fecha != null &&
                    r.Fecha.Add(r.HoraInicio) >= desde &&
                    r.Fecha.Add(r.HoraInicio) <= hasta
                );
        }

        private IQueryable<Reserva> CrearQueryFiltrada(string? nombreCliente, string? nombreServicio, DateTime? fecha, int? clienteId)
        {
            IQueryable<Reserva> query = Contexto.Set<Reserva>()
                .Include(r => r.Cliente)
                .Include(r => r.Servicio)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(nombreCliente))
            {
                string nombreNormalizado = nombreCliente.Trim();
                query = query.Where(r =>
                    (r.Cliente != null &&
                        ((r.Cliente.Nombre + " " + r.Cliente.Apellido).Contains(nombreNormalizado) ||
                         r.Cliente.Nombre.Contains(nombreNormalizado) ||
                         r.Cliente.Apellido.Contains(nombreNormalizado))) ||
                    ((r.NombreCliente ?? "") + " " + (r.ApellidoCliente ?? "")).Contains(nombreNormalizado) ||
                    (r.NombreCliente ?? "").Contains(nombreNormalizado) ||
                    (r.ApellidoCliente ?? "").Contains(nombreNormalizado));
            }

            if (!string.IsNullOrWhiteSpace(nombreServicio))
            {
                string servicioNormalizado = nombreServicio.Trim();
                query = query.Where(r => r.Servicio != null && r.Servicio.Nombre.Contains(servicioNormalizado));
            }

            if (fecha.HasValue)
            {
                DateTime fechaFiltro = fecha.Value.Date;
                query = query.Where(r => r.Fecha.Date == fechaFiltro);
            }

            if (clienteId.HasValue)
            {
                query = query.Where(r => r.ClienteId == clienteId.Value);
            }

            return query;
        }
    }
}

using AutoMapper;
using DataAcces.Interfaces;
using DataAccess.Interfaces;
using Domain.Dto;
using Domain.Dto.FiltrosDto;
using Domain.Enum;
using Domain.Exceptions;
using Domain.Models;
using Hangfire;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Services.Exceptions;
using Services.Interfaces;

namespace Services.Services
{
    public class ServicioReserva : IServicioReserva
    {
        private readonly IRepositorioReserva _repositorioReserva;
        private readonly IRepositorioReservaPendientePago _repositorioReservaPendientePago;
        private readonly IRepositorioModoDePago _repositorioModoDePago;
        private readonly IRepositorioAgenda _repositorioAgenda;
        private readonly IRepositorioBloqueHorario _repositorioBloqueHorario;
        private readonly IRepositorioDiaNoLaborable _repositorioDiaNoLaborable;
        private readonly IRepositorioUsuario _repositorioUsuario;
        private readonly IRepositorioServicio _repositorioServicio;
        private readonly IServicioEmail _servicioEmail;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly IMapper _mapper;

        public ServicioReserva(
            IRepositorioReserva repositorioReserva,
            IRepositorioReservaPendientePago repositorioReservaPendientePago,
            IRepositorioModoDePago repositorioModoDePago,
            IRepositorioAgenda repositorioAgenda,
            IRepositorioBloqueHorario repositorioBloqueHorario,
            IRepositorioDiaNoLaborable repositorioDiaNoLaborable,
            IRepositorioUsuario repositorioUsuario,
            IRepositorioServicio repositorioServicio,
            IServicioEmail servicioEmail,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            IMapper mapper)
        {
            _repositorioReserva = repositorioReserva;
            _repositorioReservaPendientePago = repositorioReservaPendientePago;
            _repositorioModoDePago = repositorioModoDePago;
            _repositorioAgenda = repositorioAgenda;
            _repositorioBloqueHorario = repositorioBloqueHorario;
            _repositorioDiaNoLaborable = repositorioDiaNoLaborable;
            _repositorioUsuario = repositorioUsuario;
            _repositorioServicio = repositorioServicio;
            _servicioEmail = servicioEmail;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _mapper = mapper;
        }

        public ReservaDto Add(CrearReservaDto dto)
        {
            return CrearReserva(dto);
        }

        public ReservaDto AddDesdePago(CrearReservaDto dto, TiposDeEstado estadoInicial, int solicitudPagoId)
        {
            return CrearReserva(dto, solicitudPagoId, estadoInicial);
        }

        private ReservaDto CrearReserva(CrearReservaDto dto, int? solicitudPagoIdExcluir = null, TiposDeEstado? estadoInicial = null)
        {
            dto.Validar();
            ValidarPoliticaDeReservaConPago(solicitudPagoIdExcluir);

            Cliente? cliente = ObtenerClienteSiExiste(dto.ClienteId);
            Servicio servicio = ObtenerServicioValido(dto.ServicioId);
            ValidarFechaReservable(dto.Fecha, dto.HoraInicio);

            Agenda agenda = ObtenerOCrearAgenda(dto.Fecha);
            TimeSpan horaFin = dto.HoraInicio.Add(TimeSpan.FromMinutes(servicio.TiempoDeDuracionMin));

            if (!agenda.EstaDisponible(dto.HoraInicio, horaFin))
            {
                throw new ExisteException("El horario esta reservado");
            }

            ValidarSinConflictosConSolicitudesPendientes(dto.Fecha, dto.HoraInicio, horaFin, solicitudPagoIdExcluir);

            Reserva reserva = cliente != null
                ? CrearReservaParaCliente(dto, cliente, servicio)
                : CrearReservaPublica(dto, servicio);

            if (estadoInicial.HasValue)
            {
                reserva.EstadoDePago = estadoInicial.Value;
            }

            Reserva reservaGuardada = _repositorioReserva.Add(reserva);
            AsociarReservaACliente(cliente, reservaGuardada);
            ReservarBloques(agenda, reservaGuardada);
            ProgramarRecordatorioSiCorresponde(dto, reservaGuardada, cliente);

            Reserva reservaCompleta = _repositorioReserva.GetById(reservaGuardada.Id);
            return _mapper.Map<ReservaDto>(reservaCompleta);
        }

        public ReservaDto GetById(int id)
        {
            Reserva reserva = _repositorioReserva.GetById(id);
            if (reserva == null)
            {
                throw new NoExisteException("No se encontro una reserva con ese Id");
            }

            return _mapper.Map<ReservaDto>(reserva);
        }

        public List<ReservaDto> GetAll()
        {
            return _mapper.Map<List<ReservaDto>>(_repositorioReserva.GetAll());
        }

        public void Remove(int id)
        {
            Reserva reserva = _repositorioReserva.GetById(id);
            if (reserva == null)
            {
                throw new NoExisteException("No se encontro una reserva con ese id");
            }

            Agenda? agenda = _repositorioAgenda.BuscarPorFecha(reserva.Fecha);
            if (agenda != null)
            {
                LiberarBloques(agenda, reserva.HoraInicio, reserva.HoraFin);
            }

            DesasociarReservaDeCliente(reserva);
            CancelarSolicitudesPendientesAsociadas(reserva.Id);
            _repositorioReserva.Remove(reserva);
        }

        public void Update(int id, ReservaDto dto)
        {
            Reserva reserva = _repositorioReserva.GetById(id);
            if (reserva == null)
            {
                throw new NoExisteException("No se encontro una reserva con ese id");
            }

            dto.Validar();
            reserva.Fecha = dto.Fecha.Date;
            reserva.Cancelada = dto.Cancelada;
            _repositorioReserva.Update(reserva);
        }

        public void Reagendar(int id, DateTime nuevaFecha, TimeSpan nuevaHoraInicio, bool esCliente)
        {
            Reserva reserva = _repositorioReserva.GetById(id);
            if (reserva == null)
            {
                throw new NoExisteException("La reserva no existe");
            }

            if (nuevaHoraInicio < TimeSpan.Zero || nuevaHoraInicio >= TimeSpan.FromHours(24))
            {
                throw new DatoIncorrectoException("Hora de inicio no válida");
            }

            DateTime fechaHoraReservaActual = reserva.Fecha.Date + reserva.HoraInicio;
            if (esCliente && fechaHoraReservaActual <= DateTime.Now.AddHours(12))
            {
                throw new DatoIncorrectoException("No se puede reagendar una reserva con menos de 12 horas de anticipación");
            }

            ValidarFechaReservable(nuevaFecha, nuevaHoraInicio);

            TimeSpan duracion = TimeSpan.FromMinutes(reserva.Servicio?.TiempoDeDuracionMin ?? 0);
            TimeSpan nuevaHoraFin = nuevaHoraInicio + duracion;
            if (nuevaHoraFin > TimeSpan.FromHours(24))
            {
                throw new DatoIncorrectoException("La nueva hora de fin supera el día");
            }

            if (reserva.Fecha.Date == nuevaFecha.Date &&
                reserva.HoraInicio == nuevaHoraInicio &&
                reserva.HoraFin == nuevaHoraFin)
            {
                return;
            }

            Agenda agendaVieja = ObtenerOCrearAgenda(reserva.Fecha);
            Agenda agendaNueva = ObtenerOCrearAgenda(nuevaFecha);

            List<BloqueHorario> bloquesViejos = agendaVieja.ObtenerBloquesHorario(reserva.HoraInicio, reserva.HoraFin);
            List<BloqueHorario> nuevosBloques = agendaNueva.ObtenerBloquesHorario(nuevaHoraInicio, nuevaHoraFin);

            bool mismaAgenda = agendaVieja.AgendaId == agendaNueva.AgendaId;
            bool disponibles = nuevosBloques.All(b =>
                b.EstaDisponible ||
                (mismaAgenda && bloquesViejos.Any(v => v.HoraInicio == b.HoraInicio && v.HoraFin == b.HoraFin)));

            if (!disponibles)
            {
                throw new ExisteException("Los nuevos bloques horarios ya están reservados");
            }

            ValidarSinConflictosConSolicitudesPendientes(nuevaFecha, nuevaHoraInicio, nuevaHoraFin);

            MarcarBloques(bloquesViejos, true);
            MarcarBloques(nuevosBloques, false);

            reserva.Fecha = nuevaFecha.Date;
            reserva.HoraInicio = nuevaHoraInicio;
            reserva.HoraFin = nuevaHoraFin;
            _repositorioReserva.Update(reserva);
        }

        public List<ReservaDto> FiltrarReservas(ReservaFiltroDto filtros)
        {
            bool tieneFiltros = !string.IsNullOrWhiteSpace(filtros.Nombrecliente) ||
                !string.IsNullOrWhiteSpace(filtros.Nombreservicio) ||
                filtros.Fecha.HasValue ||
                filtros.ClienteId.HasValue;

            return tieneFiltros
                ? MapearReservas(_repositorioReserva.Filtrar(filtros.Nombrecliente, filtros.Nombreservicio, filtros.Fecha, filtros.ClienteId))
                : MapearReservas(_repositorioReserva.Filtrar(null, null, null, null));
        }

        public (List<ReservaDto> reservas, int total) FiltrarReservasPaginadas(ReservaFiltroDto filtros)
        {
            int page = Math.Max(filtros.Page ?? 1, 1);
            int pageSize = Math.Clamp(filtros.PageSize ?? 10, 1, 100);
            var (reservas, total) = _repositorioReserva.FiltrarPaginado(
                filtros.Nombrecliente,
                filtros.Nombreservicio,
                filtros.Fecha,
                filtros.ClienteId,
                page,
                pageSize);

            return (MapearReservas(reservas), total);
        }

        public List<BloqueHorarioDto> ObtenerBloquesInicioDisponibles(DateTime fecha, int duracionMinutos)
        {
            if (_repositorioDiaNoLaborable.Existe(fecha))
            {
                throw new ExisteException("No se puede reservar en esta fecha");
            }

            if (fecha.DayOfWeek == DayOfWeek.Sunday)
            {
                throw new NoExisteException("El domingo no se trabaja");
            }

            if (duracionMinutos <= 0)
            {
                throw new DatoIncorrectoException("La duración debe ser mayor a 0.");
            }

            Agenda? agenda = _repositorioAgenda.BuscarPorFecha(fecha);
            List<BloqueHorario> bloquesTotales = (agenda?.Bloques ?? Agenda.GenerarBloquesPorDia(fecha.Date))
                .Select(b => new BloqueHorario
                {
                    BloqueHorarioId = b.BloqueHorarioId,
                    HoraInicio = b.HoraInicio,
                    HoraFin = b.HoraFin,
                    EstaDisponible = b.EstaDisponible
                })
                .ToList();

            AplicarSolicitudesPendientesActivas(fecha, bloquesTotales);
            bool esAdmin = _httpContextAccessor.HttpContext?.User?.IsInRole("Administrador") ?? false;

            List<BloqueHorario> bloquesDisponibles = esAdmin
                ? bloquesTotales
                : FiltrarBloquesSinBaches(bloquesTotales, duracionMinutos);

            return bloquesDisponibles.Select(b => new BloqueHorarioDto
            {
                HoraInicio = b.HoraInicio.ToString(@"hh\:mm"),
                HoraFin = b.HoraInicio.Add(TimeSpan.FromMinutes(duracionMinutos)).ToString(@"hh\:mm")
            }).ToList();
        }

        public async Task CancelarReserva(int id)
        {
            Reserva reserva = _repositorioReserva.GetById(id);
            if (reserva == null)
            {
                throw new NoExisteException("Reserva no existe");
            }

            reserva.Cancelada = true;
            _repositorioReserva.Update(reserva);

            Agenda? agenda = _repositorioAgenda.BuscarPorFecha(reserva.Fecha);
            if (agenda != null)
            {
                LiberarBloques(agenda, reserva.HoraInicio, reserva.HoraFin);
            }

            CancelarSolicitudesPendientesAsociadas(reserva.Id);
            DesasociarReservaDeCliente(reserva);

            string nombreCliente = reserva.Cliente != null
                ? $"{reserva.Cliente.Nombre} {reserva.Cliente.Apellido}"
                : $"{reserva.NombreCliente} {reserva.ApellidoCliente}".Trim();

            string asunto = "Cancelación de Reserva";
            string mensaje = $"La persona {nombreCliente} ha cancelado su reserva.";
            await _servicioEmail.EnviarEmailAsync("admin@ctvwapa.com", asunto, mensaje);
        }

        public void ModificarEstadoDePago(int id, TiposDeEstado estado)
        {
            Reserva reserva = _repositorioReserva.GetById(id);
            if (reserva == null)
            {
                throw new NoExisteException("La reserva no existe");
            }

            reserva.EstadoDePago = estado;
            _repositorioReserva.Update(reserva);
        }

        private Cliente? ObtenerClienteSiExiste(int? clienteId)
        {
            if (!clienteId.HasValue)
            {
                return null;
            }

            Usuario usuario = _repositorioUsuario.GetById(clienteId.Value);
            if (usuario == null)
            {
                throw new NoExisteException("Cliente no encontrado");
            }

            if (usuario is not Cliente cliente)
            {
                throw new DatoIncorrectoException("El usuario no es un cliente");
            }

            return cliente;
        }

        private Servicio ObtenerServicioValido(int servicioId)
        {
            Servicio servicio = _repositorioServicio.GetById(servicioId);
            if (servicio == null)
            {
                throw new NoExisteException("Servicio no encontrado");
            }

            return servicio;
        }

        private void ValidarFechaReservable(DateTime fecha, TimeSpan horaInicio)
        {
            if (_repositorioDiaNoLaborable.Existe(fecha))
            {
                throw new ExisteException("No se puede reservar en esta fecha");
            }

            if (fecha.DayOfWeek == DayOfWeek.Sunday)
            {
                throw new DatoIncorrectoException("El domingo no se trabaja");
            }

            DateTime fechaHoraReserva = fecha.Date + horaInicio;
            if (fechaHoraReserva <= DateTime.Now)
            {
                throw new DatoIncorrectoException("La fecha y hora de la reserva deben ser posteriores al momento actual");
            }
        }

        private void ValidarPoliticaDeReservaConPago(int? solicitudPagoIdExcluir)
        {
            if (solicitudPagoIdExcluir.HasValue)
            {
                return;
            }

            if (!RequierePagoAnticipado())
            {
                return;
            }

            bool esAdmin = _httpContextAccessor.HttpContext?.User?.IsInRole("Administrador") ?? false;
            if (esAdmin)
            {
                return;
            }

            throw new DatoIncorrectoException("La reserva se confirma únicamente después de completar el pago.");
        }

        private bool RequierePagoAnticipado()
        {
            ModoDePago? modoDePago = _repositorioModoDePago.GetAll().FirstOrDefault();
            return modoDePago?.TipoDePago != TiposDePago.SinPago;
        }

        private void ValidarSinConflictosConSolicitudesPendientes(DateTime fecha, TimeSpan horaInicio, TimeSpan horaFin, int? solicitudPagoIdExcluir = null)
        {
            DateTime utcNow = DateTime.UtcNow;
            bool existeConflicto = _repositorioReservaPendientePago
                .ObtenerActivasPorFecha(fecha.Date, utcNow)
                .Any(s => s.Id != solicitudPagoIdExcluir && HorariosSeSolapan(horaInicio, horaFin, s.HoraInicio, s.HoraFin));

            if (existeConflicto)
            {
                throw new ExisteException("El horario está temporalmente reservado por otro pago en proceso.");
            }
        }

        private void AplicarSolicitudesPendientesActivas(DateTime fecha, List<BloqueHorario> bloques)
        {
            IEnumerable<ReservaPendientePago> solicitudes = _repositorioReservaPendientePago.ObtenerActivasPorFecha(fecha.Date, DateTime.UtcNow);

            foreach (ReservaPendientePago solicitud in solicitudes)
            {
                foreach (BloqueHorario bloque in bloques.Where(b => HorariosSeSolapan(b.HoraInicio, b.HoraFin, solicitud.HoraInicio, solicitud.HoraFin)))
                {
                    bloque.EstaDisponible = false;
                }
            }
        }

        private static bool HorariosSeSolapan(TimeSpan inicioA, TimeSpan finA, TimeSpan inicioB, TimeSpan finB)
        {
            return inicioA < finB && inicioB < finA;
        }

        private Agenda ObtenerOCrearAgenda(DateTime fecha)
        {
            Agenda? agenda = _repositorioAgenda.BuscarPorFecha(fecha.Date);
            if (agenda != null)
            {
                return agenda;
            }

            agenda = new Agenda(fecha.Date);
            return _repositorioAgenda.Add(agenda);
        }

        private Reserva CrearReservaParaCliente(CrearReservaDto dto, Cliente cliente, Servicio servicio)
        {
            return new Reserva(dto.Fecha.Date, dto.HoraInicio, cliente, servicio);
        }

        private Reserva CrearReservaPublica(CrearReservaDto dto, Servicio servicio)
        {
            return new Reserva(
                dto.Fecha.Date,
                dto.HoraInicio,
                dto.NombreCliente ?? string.Empty,
                dto.ApellidoCliente ?? string.Empty,
                dto.EmailCliente ?? string.Empty,
                dto.CelularCliente ?? string.Empty,
                servicio);
        }

        private void AsociarReservaACliente(Cliente? cliente, Reserva reserva)
        {
            if (cliente == null)
            {
                return;
            }

            cliente.Reservas ??= new List<Reserva>();
            cliente.Reservas.Add(reserva);
            _repositorioUsuario.Update(cliente);
        }

        private void DesasociarReservaDeCliente(Reserva reserva)
        {
            if (!reserva.ClienteId.HasValue)
            {
                return;
            }

            Usuario usuario = _repositorioUsuario.GetById(reserva.ClienteId.Value);
            if (usuario is not Cliente cliente || cliente.Reservas == null)
            {
                return;
            }

            Reserva? reservaAsociada = cliente.Reservas.FirstOrDefault(r => r.Id == reserva.Id);
            if (reservaAsociada != null)
            {
                cliente.Reservas.Remove(reservaAsociada);
                _repositorioUsuario.Update(cliente);
            }
        }

        private void CancelarSolicitudesPendientesAsociadas(int reservaId)
        {
            IEnumerable<ReservaPendientePago> solicitudes = _repositorioReservaPendientePago.ObtenerPorReservaId(reservaId);

            foreach (ReservaPendientePago solicitud in solicitudes)
            {
                solicitud.EstadoPago = "cancelled";
                solicitud.ReservaId = null;
                solicitud.Reserva = null;
                _repositorioReservaPendientePago.Update(solicitud);
            }
        }

        private void ReservarBloques(Agenda agenda, Reserva reserva)
        {
            List<BloqueHorario> bloquesReservados = agenda.ObtenerBloquesAReservar(reserva);
            MarcarBloques(bloquesReservados, false);
        }

        private void LiberarBloques(Agenda agenda, TimeSpan horaInicio, TimeSpan horaFin)
        {
            List<BloqueHorario> bloques = agenda.ObtenerBloquesHorario(horaInicio, horaFin);
            MarcarBloques(bloques, true);
        }

        private void MarcarBloques(IEnumerable<BloqueHorario> bloques, bool disponible)
        {
            foreach (BloqueHorario bloque in bloques)
            {
                bloque.EstaDisponible = disponible;
                _repositorioBloqueHorario.Update(bloque);
            }
        }

        private void ProgramarRecordatorioSiCorresponde(CrearReservaDto dto, Reserva reserva, Cliente? cliente)
        {
            bool hangfireEnabled = _configuration.GetValue<bool>("Features:EnableHangfire");
            bool emailEnabled = _configuration.GetValue<bool>("Features:EnableEmailSending");

            if (!hangfireEnabled || !emailEnabled)
            {
                return;
            }

            DateTime fechaReservaLocal = DateTime.SpecifyKind(reserva.Fecha + reserva.HoraInicio, DateTimeKind.Unspecified);
            DateTime fechaRecordatorioLocal = fechaReservaLocal.AddHours(-48);

            if (fechaRecordatorioLocal <= DateTime.Now)
            {
                return;
            }

            if (cliente != null)
            {
                BackgroundJob.Schedule(() =>
                    _servicioEmail.EnviarRecordatorioReserva(cliente.Email, fechaReservaLocal, cliente.Nombre),
                    fechaRecordatorioLocal);
                return;
            }

            BackgroundJob.Schedule(() =>
                _servicioEmail.EnviarRecordatorioReserva(dto.EmailCliente ?? string.Empty, fechaReservaLocal, dto.NombreCliente ?? "Cliente"),
                fechaRecordatorioLocal);
        }

        private List<BloqueHorario> FiltrarBloquesSinBaches(List<BloqueHorario> todos, int duracionMinutos)
        {
            int bloquesNecesarios = duracionMinutos / 10;
            var resultadoManana = new List<BloqueHorario>();
            var resultadoTarde = new List<BloqueHorario>();
            TimeSpan horaLimiteManana = new TimeSpan(13, 0, 0);

            List<BloqueHorario> bloquesManana = todos.Where(b => b.HoraInicio < horaLimiteManana).ToList();
            List<BloqueHorario> bloquesTarde = todos.Where(b => b.HoraInicio >= horaLimiteManana).ToList();

            List<BloqueHorario> reservasManana = bloquesManana.Where(b => !b.EstaDisponible).OrderBy(b => b.HoraInicio).ToList();
            List<BloqueHorario> reservasTarde = bloquesTarde.Where(b => !b.EstaDisponible).OrderBy(b => b.HoraInicio).ToList();

            bool diaLibre = !reservasManana.Any() && !reservasTarde.Any();

            if (diaLibre)
            {
                resultadoManana.AddRange(FiltrarSinBaches(bloquesManana, bloquesNecesarios));
                resultadoTarde.AddRange(FiltrarSinBaches(bloquesTarde, bloquesNecesarios));
            }
            else
            {
                if (!reservasManana.Any())
                {
                    resultadoManana.AddRange(FiltrarSinBaches(bloquesManana, bloquesNecesarios));
                }
                else
                {
                    foreach (BloqueHorario reserva in reservasManana)
                    {
                        resultadoManana.AddRange(BloquesAdyacentes(bloquesManana, reserva, bloquesNecesarios));
                    }
                }

                if (!reservasTarde.Any())
                {
                    resultadoTarde.AddRange(FiltrarSinBaches(bloquesTarde, bloquesNecesarios));
                }
                else
                {
                    foreach (BloqueHorario reserva in reservasTarde)
                    {
                        resultadoTarde.AddRange(BloquesAdyacentes(bloquesTarde, reserva, bloquesNecesarios));
                    }
                }
            }

            return resultadoManana.Concat(resultadoTarde).Distinct().ToList();
        }

        private List<BloqueHorario> FiltrarSinBaches(List<BloqueHorario> bloques, int bloquesNecesarios)
        {
            var resultado = new List<BloqueHorario>();
            for (int i = 0; i <= bloques.Count - bloquesNecesarios; i++)
            {
                List<BloqueHorario> subrango = bloques.Skip(i).Take(bloquesNecesarios).ToList();
                if (subrango.All(b => b.EstaDisponible))
                {
                    resultado.Add(subrango.First());
                    i += bloquesNecesarios - 1;
                }
            }

            return resultado;
        }

        private List<BloqueHorario> BloquesAdyacentes(List<BloqueHorario> bloques, BloqueHorario reserva, int bloquesNecesarios)
        {
            var lista = new List<BloqueHorario>();
            int idx = bloques.IndexOf(reserva);

            int anteriorIdx = idx - bloquesNecesarios;
            if (anteriorIdx >= 0)
            {
                List<BloqueHorario> anterior = bloques.Skip(anteriorIdx).Take(bloquesNecesarios).ToList();
                if (anterior.All(b => b.EstaDisponible))
                {
                    lista.Add(anterior.First());
                }
            }

            int siguienteIdx = idx + 1;
            if (siguienteIdx + bloquesNecesarios - 1 < bloques.Count)
            {
                List<BloqueHorario> siguiente = bloques.Skip(siguienteIdx).Take(bloquesNecesarios).ToList();
                if (siguiente.All(b => b.EstaDisponible))
                {
                    lista.Add(siguiente.First());
                }
            }

            return lista;
        }

        private List<ReservaDto> MapearReservas(IEnumerable<Reserva> reservas)
        {
            return _mapper.Map<List<ReservaDto>>(reservas);
        }
    }
}

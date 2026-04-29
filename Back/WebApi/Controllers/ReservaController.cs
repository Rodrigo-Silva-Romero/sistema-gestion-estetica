using Domain.Dto;
using Domain.Dto.FiltrosDto;
using Domain.Enum;
using Domain.Exceptions;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Services.Exceptions;
using Services.Interfaces;
using System.Security.Claims;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReservaController : Controller
    {
        private readonly IServicioReserva _servicioReserva;
        private readonly IServicioEmail _servicioEmail;

        public ReservaController(IServicioReserva servicioReserva, IServicioEmail servicioEmail)
        {
            _servicioReserva = servicioReserva;
            _servicioEmail = servicioEmail;
        }

        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(_servicioReserva.GetAll());
        }

        [Authorize]
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                IActionResult? acceso = ValidarAccesoAReserva(id);
                if (acceso != null)
                {
                    return acceso;
                }

                ReservaDto reserva = _servicioReserva.GetById(id);
                return Ok(reserva);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize]
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                IActionResult? acceso = ValidarAccesoAReserva(id);
                if (acceso != null)
                {
                    return acceso;
                }

                _servicioReserva.Remove(id);
                return Ok("Reserva cancelada con exito");
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DbUpdateException)
            {
                return Conflict("No se pudo eliminar la reserva porque tiene datos relacionados.");
            }
        }

        [Authorize]
        [HttpPatch("cancelar/{id}")]
        public async Task<IActionResult> Cancelar(int id)
        {
            try
            {
                IActionResult? acceso = ValidarAccesoAReserva(id);
                if (acceso != null)
                {
                    return acceso;
                }

                await _servicioReserva.CancelarReserva(id);
                return Ok("Cancelado con éxito");
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UsuarioNoCliente ex)
            {
                return UnprocessableEntity(ex.Message);
            }
        }

        [Authorize(Roles = "Administrador")]
        [HttpGet("probar-email")]
        public IActionResult ProbarEmail()
        {
            BackgroundJob.Enqueue(() =>
                _servicioEmail.EnviarRecordatorioReserva("admin@ctvwapa.com", DateTime.Now.AddMinutes(1), "Prueba"));

            return Ok("Job programado para dentro de 1 minuto.");
        }

        [AllowAnonymous]
        [HttpPost]
        public IActionResult Post([FromBody] CrearReservaDto reservaDto)
        {
            try
            {
                ReservaDto reserva = _servicioReserva.Add(reservaDto);
                return Ok(reserva);
            }
            catch (ExisteException ex)
            {
                return Conflict(ex.Message);
            }
            catch (FechaInvalidaException ex)
            {
                return Conflict(ex.Message);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
        }

        [Authorize(Roles = "Administrador")]
        [HttpPut("{id}")]
        public IActionResult Put(int id, [FromBody] ReservaDto reservaDto)
        {
            try
            {
                _servicioReserva.Update(id, reservaDto);
                return Ok("Modificado con exito");
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize]
        [HttpPatch("{id}/fechahora")]
        public IActionResult Reagendar(int id, [FromBody] ReservaFechaHoraDto dto)
        {
            try
            {
                IActionResult? acceso = ValidarAccesoAReserva(id);
                if (acceso != null)
                {
                    return acceso;
                }

                bool esCliente = User.IsInRole("Cliente");
                _servicioReserva.Reagendar(id, dto.Fecha, dto.HoraInicio, esCliente);
                return Ok("Fecha y hora modificadas con éxito");
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ExisteException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [Authorize(Roles = "Administrador")]
        [HttpPatch("{id}/EstadoDePago")]
        public IActionResult ModificarEstadoDePago(int id, [FromBody] EstadoDePagoDto dto)
        {
            try
            {
                _servicioReserva.ModificarEstadoDePago(id, dto.EstadoDePago);
                return Ok("Estado de pago modificado con éxito");
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize]
        [HttpGet("Filtrar")]
        public IActionResult GetReservasPorFiltro([FromQuery] ReservaFiltroDto filtros)
        {
            if (User.IsInRole("Cliente"))
            {
                filtros.ClienteId = ObtenerUsuarioIdActual();
            }

            if (filtros.Page.HasValue || filtros.PageSize.HasValue)
            {
                var (reservas, total) = _servicioReserva.FiltrarReservasPaginadas(filtros);
                return Ok(new
                {
                    data = reservas,
                    totalItems = total
                });
            }

            return Ok(_servicioReserva.FiltrarReservas(filtros));
        }

        [AllowAnonymous]
        [HttpGet("bloques-disponibles")]
        public IActionResult GetBloquesDisponibles([FromQuery] DateTime fecha, [FromQuery] int duracionMinutos)
        {
            try
            {
                List<BloqueHorarioDto> bloques = _servicioReserva.ObtenerBloquesInicioDisponibles(fecha, duracionMinutos);
                return Ok(bloques);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (ExisteException ex)
            {
                return Conflict(ex.Message);
            }
        }

        private IActionResult? ValidarAccesoAReserva(int idReserva)
        {
            if (User.IsInRole("Administrador"))
            {
                return null;
            }

            int? usuarioId = ObtenerUsuarioIdActual();
            if (!usuarioId.HasValue)
            {
                return Forbid();
            }

            ReservaDto reserva = _servicioReserva.GetById(idReserva);
            return reserva.ClienteId == usuarioId.Value ? null : Forbid();
        }

        private int? ObtenerUsuarioIdActual()
        {
            string? claimId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claimId, out int usuarioId) ? usuarioId : null;
        }
    }
}

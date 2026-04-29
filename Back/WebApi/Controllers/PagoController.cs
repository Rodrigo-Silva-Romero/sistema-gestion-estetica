using Domain.Dto;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Services.Exceptions;
using Services.Interfaces;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PagoController : Controller
    {
        private readonly IServicioPago _servicioPago;
        private readonly ILogger<PagoController> _logger;

        public PagoController(IServicioPago servicioPago, ILogger<PagoController> logger)
        {
            _servicioPago = servicioPago;
            _logger = logger;
        }

        [HttpPost("reserva-pendiente")]
        public IActionResult CrearReservaPendiente([FromBody] CrearReservaDto dto)
        {
            try
            {
                CrearReservaPendientePagoResultadoDto resultado = _servicioPago.CrearReservaPendiente(dto);
                return Ok(resultado);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ExisteException ex)
            {
                return Conflict(ex.Message);
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
        }

        [HttpPost("preferencias")]
        public async Task<IActionResult> CrearPreferencia([FromBody] CrearPagoDto dto)
        {
            try
            {
                CrearPreferenciaResultado resultado = await _servicioPago.CrearPreferenciaAsync(dto);
                return Ok(resultado);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creando preferencia de pago");
                return Problem("No se pudo crear la preferencia de pago.");
            }
        }

        [HttpPost("confirmar-retorno")]
        public async Task<IActionResult> ConfirmarRetorno([FromBody] ConfirmarPagoRetornoDto dto)
        {
            try
            {
                ConfirmarPagoRetornoResultadoDto resultado = await _servicioPago.ConfirmarRetornoAsync(dto);
                return Ok(resultado);
            }
            catch (NoExisteException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirmando retorno de pago");
                return Problem("No se pudo confirmar el retorno del pago.");
            }
        }

        [HttpGet("{preferenceId}")]
        public async Task<IActionResult> ObtenerPorPref(string preferenceId)
        {
            var pago = await _servicioPago.ObtenerPorPrefAsync(preferenceId);
            return pago is null ? NotFound() : Ok(pago);
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> Webhook(
            [FromQuery] string? type,
            [FromQuery] long? data_id,
            [FromQuery(Name = "id")] long? idV1,
            [FromQuery(Name = "topic")] string? topic)
        {
            _logger.LogInformation(
                "Webhook MP recibido. type={type}, dataId={dataId}, topic={topic}, idV1={idV1}",
                type, data_id, topic, idV1);

            try
            {
                await _servicioPago.ProcesarWebhookAsync(type, data_id, idV1, topic);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando webhook MP");
            }

            return Ok();
        }
    }
}

using Domain.Dto;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Exceptions;
using Services.Interfaces;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutenticacionController : Controller
    {
        private readonly IServicioAutenticacion _servicioAutenticacion;

        public AutenticacionController(IServicioAutenticacion servicioAutenticacion)
        {
            _servicioAutenticacion = servicioAutenticacion;
        }

        [AllowAnonymous]
        [HttpPost("Login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Login([FromBody] LoginDto loginDto)
        {
            try
            {
                UsuarioDto? usuario = _servicioAutenticacion.Login(loginDto.Email, loginDto.Password);
                if (usuario == null ||
                    string.IsNullOrWhiteSpace(usuario.Email) ||
                    string.IsNullOrWhiteSpace(usuario.Nombre) ||
                    string.IsNullOrWhiteSpace(usuario.NombreTipoUsuario))
                {
                    return Unauthorized("No se pudo generar la sesión.");
                }

                string tokenJwt = _servicioAutenticacion.GenerarTokenJwt(
                    usuario.Email,
                    usuario.Nombre,
                    usuario.NombreTipoUsuario,
                    usuario.Id);

                return Ok(new
                {
                    token = tokenJwt,
                    idUsuario = usuario.Id,
                    rolUsuario = usuario.NombreTipoUsuario,
                    isDemo = false
                });
            }
            catch (NoExisteException ex)
            {
                return Unauthorized(ex.Message);
            }
        }

        [AllowAnonymous]
        [HttpPost("GoogleLogin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDto dto)
        {
            try
            {
                var (usuario, tokenJwt) = await _servicioAutenticacion.GoogleLoginAsync(dto.IdToken);
                if (string.IsNullOrWhiteSpace(usuario.NombreTipoUsuario))
                {
                    return Unauthorized("No se pudo generar la sesión.");
                }

                return Ok(new
                {
                    idUsuario = usuario.Id,
                    rolUsuario = usuario.NombreTipoUsuario,
                    token = tokenJwt,
                    isDemo = false
                });
            }
            catch (NoExisteException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno: {ex.Message}");
            }
        }

        [AllowAnonymous]
        [HttpPost("GoogleDemoLogin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> GoogleDemoLogin()
        {
            try
            {
                var (usuario, tokenJwt) = await _servicioAutenticacion.GoogleDemoLoginAsync();
                return Ok(new
                {
                    idUsuario = usuario.Id,
                    rolUsuario = usuario.NombreTipoUsuario,
                    token = tokenJwt,
                    isDemo = true
                });
            }
            catch (DatoIncorrectoException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
        }

        [AllowAnonymous]
        [HttpPost("Logout")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult Logout()
        {
            return Ok("Sesión cerrada correctamente.");
        }
    }
}

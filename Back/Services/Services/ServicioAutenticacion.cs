using AutoMapper;
using DataAccess.Interfaces;
using Domain.Dto;
using Domain.Exceptions;
using Domain.Models;
using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Services.Exceptions;
using Services.Interfaces;
using Services.Security;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Services.Services
{
    public class ServicioAutenticacion : IServicioAutenticacion
    {
        private readonly IRepositorioUsuario _repositorioUsuario;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly IServicioUsuario _servicioUsuario;

        public ServicioAutenticacion(
            IRepositorioUsuario repositorioUsuario,
            IMapper mapper,
            IConfiguration configuration,
            IServicioUsuario servicioUsuario)
        {
            _repositorioUsuario = repositorioUsuario;
            _mapper = mapper;
            _configuration = configuration;
            _servicioUsuario = servicioUsuario;
        }

        public UsuarioDto? Login(string email, string password)
        {
            Usuario? usuario = _repositorioUsuario.ObtenerPorEmail(email);

            if (usuario == null || !PasswordManager.VerifyPassword(usuario.Password, password))
            {
                throw new NoExisteException("Las credenciales no son válidas.");
            }

            if (PasswordManager.IsLegacyPlainText(usuario.Password))
            {
                usuario.Password = PasswordManager.HashPassword(password);
                _repositorioUsuario.Update(usuario);
            }

            return MapearUsuario(usuario);
        }

        public string GenerarTokenJwt(string emailUsuario, string nombreUsuario, string rol, int id, bool esDemo = false)
        {
            string claveSecreta = _configuration["ClaveSecreta:Clave"]
                ?? throw new InvalidOperationException("No se configuró la clave secreta JWT.");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, id.ToString()),
                new Claim(ClaimTypes.Email, emailUsuario),
                new Claim(ClaimTypes.Name, nombreUsuario),
                new Claim(ClaimTypes.Role, rol)
            };

            if (esDemo)
            {
                claims.Add(new Claim("is_demo", "true"));
            }

            var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveSecreta));

            var token = new JwtSecurityToken(
                issuer: "https://servidor_seguridad",
                audience: "https://servidor_protegido",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(30),
                signingCredentials: new SigningCredentials(clave, SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<(UsuarioDto usuario, string tokenJwt)> GoogleLoginAsync(string idToken)
        {
            string clientId = _configuration["Google:ClientId"] ?? string.Empty;
            bool realGoogleEnabled = _configuration.GetValue<bool>("Features:EnableRealGoogleAuth");

            if (!realGoogleEnabled || string.IsNullOrWhiteSpace(clientId))
            {
                throw new DatoIncorrectoException("Google Auth no está configurado en este entorno.");
            }

            var validationSettings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            };

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, validationSettings);
            UsuarioDto usuario = ObtenerOCrearClienteGoogle(payload.Email, payload.Name);
            string tokenJwt = GenerarTokenJwt(usuario.Email, usuario.Nombre, usuario.TipoUsuario.ToString(), usuario.Id);

            return (usuario, tokenJwt);
        }

        public Task<(UsuarioDto usuario, string tokenJwt)> GoogleDemoLoginAsync()
        {
            if (!_configuration.GetValue<bool>("Features:EnableDemoGoogleAuth"))
            {
                throw new DatoIncorrectoException("El login demo de Google no está habilitado.");
            }

            string demoEmail = _configuration["Demo:GoogleEmail"] ?? "google.demo@gmail.com";
            UsuarioDto usuario = _servicioUsuario.ObtenerPorEmail(demoEmail)
                ?? _servicioUsuario.Add(new ClienteGoogleDto(demoEmail, "Google", "Demo"));

            string tokenJwt = GenerarTokenJwt(usuario.Email, usuario.Nombre, usuario.TipoUsuario.ToString(), usuario.Id, esDemo: true);
            return Task.FromResult((usuario, tokenJwt));
        }

        private UsuarioDto ObtenerOCrearClienteGoogle(string email, string nombreCompleto)
        {
            UsuarioDto? usuarioEncontrado = _servicioUsuario.ObtenerPorEmail(email);

            if (usuarioEncontrado != null)
            {
                return usuarioEncontrado;
            }

            string[] partes = nombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string nombre = partes.FirstOrDefault() ?? "Google";
            string apellido = partes.Skip(1).FirstOrDefault() ?? "User";

            return _servicioUsuario.Add(new ClienteGoogleDto(email, nombre, apellido));
        }

        private UsuarioDto MapearUsuario(Usuario usuario)
        {
            if (usuario is Administrador admin)
            {
                return _mapper.Map<AdministradorDto>(admin);
            }

            if (usuario is Cliente cliente)
            {
                return _mapper.Map<ClienteDto>(cliente);
            }

            throw new NoExisteException("Tipo de usuario desconocido.");
        }
    }
}

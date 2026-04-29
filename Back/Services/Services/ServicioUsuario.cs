using AutoMapper;
using DataAccess.Interfaces;
using Domain.Dto;
using Domain.Dto.FiltrosDto;
using Domain.Exceptions;
using Domain.Models;
using Services.Exceptions;
using Services.Interfaces;
using Services.Security;

namespace Services.Services
{
    public class ServicioUsuario : IServicioUsuario
    {
        private readonly IRepositorioUsuario _repositorioUsuario;
        private readonly IServicioCodigo _servicioCodigo;
        private readonly IServicioEmail _servicioEmail;
        private readonly IMapper _mapper;

        public ServicioUsuario(
            IRepositorioUsuario repositorioUsuario,
            IMapper mapper,
            IServicioCodigo servicioCodigo,
            IServicioEmail servicioEmail)
        {
            _repositorioUsuario = repositorioUsuario;
            _mapper = mapper;
            _servicioCodigo = servicioCodigo;
            _servicioEmail = servicioEmail;
        }

        public UsuarioDto Add(UsuarioDto dto)
        {
            if (dto is ClienteDto clienteDto)
            {
                return AgregarCliente(clienteDto);
            }

            if (dto is AdministradorDto adminDto)
            {
                return AgregarAdministrador(adminDto);
            }

            if (dto is ClienteGoogleDto clienteGoogleDto)
            {
                return AgregarClienteGoogle(clienteGoogleDto);
            }

            throw new NoExisteException("Tipo de usuario no reconocido.");
        }

        public UsuarioDto AgregarAdministrador(AdministradorDto dto)
        {
            dto.Validar();

            if (_repositorioUsuario.ExisteEmail(dto.Email))
            {
                throw new ExisteException("Ya existe un usuario con ese email.");
            }

            dto.Password = PasswordManager.HashPassword(dto.Password);
            Administrador admin = _mapper.Map<Administrador>(dto);
            Usuario guardado = _repositorioUsuario.Add(admin);

            return _mapper.Map<AdministradorDto>(guardado);
        }

        public UsuarioDto AgregarCliente(ClienteDto dto)
        {
            dto.Validar();

            if (_repositorioUsuario.ExisteEmail(dto.Email))
            {
                throw new ExisteException("Ya existe un usuario con ese email.");
            }

            dto.Password = PasswordManager.HashPassword(dto.Password);
            Cliente cli = _mapper.Map<Cliente>(dto);
            Usuario guardado = _repositorioUsuario.Add(cli);

            return _mapper.Map<ClienteDto>(guardado);
        }

        public ClienteGoogleDto AgregarClienteGoogle(ClienteGoogleDto dto)
        {
            dto.Validar();

            if (_repositorioUsuario.ExisteEmail(dto.Email))
            {
                Usuario existente = _repositorioUsuario.ObtenerPorEmail(dto.Email);
                if (existente is Cliente clienteExistente)
                {
                    return _mapper.Map<ClienteGoogleDto>(clienteExistente);
                }
            }

            Cliente clienteGoogle = _mapper.Map<Cliente>(dto);
            Usuario guardado = _repositorioUsuario.Add(clienteGoogle);

            return _mapper.Map<ClienteGoogleDto>(guardado);
        }

        public void Remove(int id)
        {
            Usuario usu = _repositorioUsuario.GetById(id);

            if (usu == null)
            {
                throw new NoExisteException("No se encontro un cliente con ese id");
            }

            if (usu is Cliente && _repositorioUsuario.TieneReservas(id))
            {
                throw new TieneReservas("No se puede eliminar el cliente porque tiene reservas asociadas.");
            }

            _repositorioUsuario.Remove(usu);
        }

        public List<ClienteDto> ObtenerTodos()
        {
            IEnumerable<Usuario> usuarios = _repositorioUsuario.GetAll();
            IEnumerable<Cliente> clientes = usuarios.OfType<Cliente>();
            return _mapper.Map<List<ClienteDto>>(clientes);
        }

        public void DesactivarCliente(int id)
        {
            Usuario usuario = _repositorioUsuario.GetById(id);
            if (usuario == null)
            {
                throw new NoExisteException("Usuario no existe");
            }

            if (usuario is not Cliente cliente)
            {
                throw new UsuarioNoCliente("El usuario no es un cliente");
            }

            cliente.Activo = false;
            _repositorioUsuario.Update(cliente);
        }

        public List<ClienteDto> FiltrarClientes(ClienteFiltrosDto filtros)
        {
            var clientes = _repositorioUsuario.FiltrarClientes(filtros.Nombre, filtros.Fecha);
            return _mapper.Map<List<ClienteDto>>(clientes);
        }

        public (List<ClienteDto> clientes, int total) ObtenerClientesPaginados(int page, int pageSize)
        {
            var clientes = _repositorioUsuario.ObtenerClientesPaginados(page, pageSize);
            var total = _repositorioUsuario.ContarClientes();
            return (_mapper.Map<List<ClienteDto>>(clientes), total);
        }

        public UsuarioDto? ObtenerPorEmail(string email)
        {
            Usuario? usuario = _repositorioUsuario.ObtenerPorEmail(email);
            return usuario == null ? null : MapearUsuario(usuario);
        }

        public UsuarioDto GetById(int id)
        {
            Usuario? usuario = _repositorioUsuario.GetById(id);

            if (usuario == null)
            {
                throw new NoExisteException("No existe un usuario con ese id");
            }

            return MapearUsuario(usuario);
        }

        public void CambiarPassword(string email, string nuevaPassword)
        {
            Usuario usuario = _repositorioUsuario.ObtenerPorEmail(email);
            if (usuario == null)
            {
                throw new NoExisteException("No se encontró un usuario con ese email.");
            }

            usuario.Password = PasswordManager.HashPassword(nuevaPassword);
            _repositorioUsuario.Update(usuario);
        }

        public void ConfirmarRecuperacionContrasenia(string email, string codigo, string nuevaPassword)
        {
            if (!_servicioCodigo.VerificarCodigo(email, codigo))
            {
                throw new NoExisteException("Código inválido o expirado.");
            }

            CambiarPassword(email, nuevaPassword);
            _servicioCodigo.EliminarCodigo(email);
        }

        public async Task EnviarCodigoRecuperacionAsync(string email)
        {
            Usuario usuario = _repositorioUsuario.ObtenerPorEmail(email);
            if (usuario == null)
            {
                throw new NoExisteException("No se encontró usuario con ese email.");
            }

            string codigo = new Random().Next(100000, 999999).ToString();
            _servicioCodigo.GuardarCodigo(email, codigo);

            string cuerpo = $"<p>Tu código de recuperación es: <strong>{codigo}</strong></p>";
            await _servicioEmail.EnviarEmailAsync(email, "Código de recuperación", cuerpo);
        }

        public void CambiarPasswordPerfil(string email, string passwordActual, string nuevaPassword)
        {
            Usuario usuario = _repositorioUsuario.ObtenerPorEmail(email);
            if (usuario == null)
            {
                throw new NoExisteException("Usuario no encontrado.");
            }

            if (!PasswordManager.VerifyPassword(usuario.Password, passwordActual))
            {
                throw new DatoIncorrectoException("La contraseña actual no es correcta.");
            }

            usuario.Password = PasswordManager.HashPassword(nuevaPassword);
            _repositorioUsuario.Update(usuario);
        }

        public UsuarioDto CambiarDatosPersonalesAsync(string email, CambiarDatosPersonalesDto dto)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new DatoIncorrectoException("Email inválido.");
            }

            Usuario usuario = _repositorioUsuario.ObtenerPorEmail(email);
            if (usuario == null)
            {
                throw new NoExisteException("Usuario no encontrado");
            }

            usuario.Nombre = dto.Nombre;
            usuario.Apellido = dto.Apellido;

            if (usuario is Cliente cli)
            {
                cli.Celular = dto.Celular;
            }

            _repositorioUsuario.Update(usuario);
            return _mapper.Map<UsuarioDto>(usuario);
        }

        private UsuarioDto MapearUsuario(Usuario usuario)
        {
            return usuario switch
            {
                Cliente cliente => _mapper.Map<ClienteDto>(cliente),
                Administrador admin => _mapper.Map<AdministradorDto>(admin),
                _ => throw new InvalidOperationException("Tipo de usuario no reconocido.")
            };
        }
    }
}

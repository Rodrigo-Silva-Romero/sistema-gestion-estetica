using Domain.Exceptions;
using Domain.Models;
using System.Text.RegularExpressions;

namespace Domain.Dto
{
    public class ClienteGoogleDto : UsuarioDto
    {
        public ClienteGoogleDto(string email, string nombre, string apellido) : base(email, nombre, apellido)
        {
            TipoUsuario = TipoUsuario.Cliente;
        }

        public ClienteGoogleDto()
        {
            TipoUsuario = TipoUsuario.Cliente;
            OrigenCreacion = string.Empty;
        }

        public override void Validar()
        {
            if (string.IsNullOrWhiteSpace(Nombre))
            {
                throw new DatoIncorrectoException("El nombre no puede estar vacío");
            }

            if (string.IsNullOrWhiteSpace(Apellido))
            {
                throw new DatoIncorrectoException("El apellido no puede estar vacío");
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                throw new DatoIncorrectoException("El email no puede estar vacío");
            }

            if (!Regex.IsMatch(Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                throw new DatoIncorrectoException("El email no tiene un formato válido.");
            }
        }
    }
}

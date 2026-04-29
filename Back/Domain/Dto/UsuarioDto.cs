using Domain.Exceptions;
using Domain.Interfaces;
using Domain.Models;
using System.Text.RegularExpressions;

namespace Domain.Dto
{
    public class UsuarioDto : IValidable
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public TipoUsuario TipoUsuario { get; set; }
        public string NombreTipoUsuario { get; set; } = string.Empty;
        public string OrigenCreacion { get; set; } = string.Empty;

        public UsuarioDto(string email, string password, string nombre, string apellido, string origenCreacion)
        {
            Email = email;
            Password = password;
            Nombre = nombre;
            Apellido = apellido;
            OrigenCreacion = origenCreacion;
        }

        public UsuarioDto(string email, string nombre, string apellido)
        {
            Email = email;
            Nombre = nombre;
            Apellido = apellido;
        }

        public UsuarioDto()
        {
        }

        public virtual void Validar()
        {
            ValidarApellido();
            ValidarNombre();
            ValidarEmail();

            if (OrigenCreacion != "admin")
            {
                ValidarPassword();
            }
        }

        private void ValidarNombre()
        {
            if (string.IsNullOrWhiteSpace(Nombre))
            {
                throw new DatoIncorrectoException("El nombre no puede estar vacío");
            }
        }

        private void ValidarApellido()
        {
            if (string.IsNullOrWhiteSpace(Apellido))
            {
                throw new DatoIncorrectoException("El apellido no puede estar vacío");
            }
        }

        private void ValidarEmail()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                throw new DatoIncorrectoException("El email no puede estar vacío");
            }

            if (!Regex.IsMatch(Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                throw new DatoIncorrectoException("El email no tiene un formato válido.");
            }
        }

        private void ValidarPassword()
        {
            if (string.IsNullOrEmpty(Password))
            {
                throw new DatoIncorrectoException("El password no puede estar vacío");
            }

            if (Password.Length < 6)
            {
                throw new DatoIncorrectoException("La contraseña tiene que tener al menos 6 caracteres");
            }

            if (!Password.Any(char.IsUpper))
            {
                throw new DatoIncorrectoException("La contraseña tiene que contener al menos una letra mayúscula");
            }

            if (!Password.Any(char.IsLower))
            {
                throw new DatoIncorrectoException("La contraseña tiene que contener al menos una letra minúscula");
            }

            if (!Password.Any(char.IsDigit))
            {
                throw new DatoIncorrectoException("La contraseña tiene que contener al menos un dígito");
            }

            if (!Password.Any(char.IsPunctuation))
            {
                throw new DatoIncorrectoException("La contraseña tiene que contener al menos un signo de puntuación");
            }

            if (Password != Password.Trim())
            {
                throw new DatoIncorrectoException("La contraseña no puede tener espacios ni al principio ni al final");
            }
        }
    }
}

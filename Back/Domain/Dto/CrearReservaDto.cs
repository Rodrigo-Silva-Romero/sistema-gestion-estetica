using Domain.Exceptions;
using Domain.Interfaces;
using System.Text.RegularExpressions;

namespace Domain.Dto
{
    public class CrearReservaDto : IValidable
    {
        public DateTime Fecha { get; set; }
        public int? ClienteId { get; set; }
        public string? NombreCliente { get; set; }
        public string? ApellidoCliente { get; set; }
        public string? EmailCliente { get; set; }
        public string? CelularCliente { get; set; }
        public int ServicioId { get; set; }
        public TimeSpan HoraInicio { get; set; }

        public void Validar()
        {
            ValidarFecha();
            ValidarServicio();
            ValidarCliente();
            ValidarEmail();
            ValidarCelular();
        }

        private void ValidarServicio()
        {
            if (ServicioId <= 0)
            {
                throw new DatoIncorrectoException("Se debe seleccionar un servicio.");
            }
        }

        private void ValidarFecha()
        {
            if (Fecha == DateTime.MinValue)
            {
                throw new FechaInvalidaException("La fecha no puede ser nula.");
            }

            Fecha = Fecha.Date;
        }

        private void ValidarCliente()
        {
            if (ClienteId.HasValue)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(NombreCliente))
            {
                throw new DatoIncorrectoException("Debe ingresar su nombre.");
            }

            if (string.IsNullOrWhiteSpace(ApellidoCliente))
            {
                throw new DatoIncorrectoException("Debe ingresar su apellido.");
            }

            if (string.IsNullOrWhiteSpace(EmailCliente))
            {
                throw new DatoIncorrectoException("Debe ingresar su correo electrónico.");
            }

            if (string.IsNullOrWhiteSpace(CelularCliente))
            {
                throw new DatoIncorrectoException("Debe ingresar su teléfono.");
            }
        }

        public void ValidarCelular()
        {
            if (!ClienteId.HasValue && !Regex.IsMatch(CelularCliente ?? string.Empty, @"^09\d{7}$"))
            {
                throw new DatoIncorrectoException("El celular debe comenzar con 09 y tener 9 dígitos.");
            }
        }

        private void ValidarEmail()
        {
            if (!ClienteId.HasValue && !Regex.IsMatch(EmailCliente ?? string.Empty, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                throw new DatoIncorrectoException("El email no tiene un formato válido.");
            }
        }
    }
}

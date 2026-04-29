using Domain.Exceptions;
using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Domain.Dto
{ 
    public class GiftCardDto : IValidable
    {
        public double Monto { get; set; }
        public string NombreComprador { get; set; }
        public string EmailComprador { get; set; }
        public string NombreDestinatario { get; set; }
        public string CelularComprador { get; set; }
        public string Mensaje { get; set; }

        public GiftCardDto(double monto, string nombreComprador, string emailComprador, string nombreDestinatario, string celularComprador, string mensaje)
        {
            Monto=monto;
            NombreComprador = nombreComprador;
            EmailComprador = emailComprador;
            NombreDestinatario=nombreDestinatario;
            CelularComprador = celularComprador;
            Mensaje=mensaje;
        }
        public GiftCardDto() { }


        public void Validar()
        {
            ValidarMonto();
            ValidarNombreComprador();
            ValidarEmailComprador();
            ValidarCelularComprador();
        }

        private void ValidarCelularComprador()
        {
            if (string.IsNullOrEmpty(CelularComprador))
                throw new DatoIncorrectoException("El Celular del comprador no puede estar vacío, si no tiene uno actualicelo en la seccion de datos personales.");
        }

        private void ValidarEmailComprador()
        {
            if (string.IsNullOrEmpty(EmailComprador))
                throw new DatoIncorrectoException("El Email del comprador no puede estar vacío.");
            if (!EsEmailValido(EmailComprador))
            {
                throw new DatoIncorrectoException("El Email del comprador no tiene un formato válido.");
            }
        }

        private void ValidarNombreComprador()
        {
            if (string.IsNullOrEmpty(NombreComprador))
                throw new DatoIncorrectoException("El Nombre del comprador no puede estar vacío.");
        }

        public void ValidarMonto()
        {
            if (Monto == null)
                throw new DatoIncorrectoException("El monto no puede ser nula.");

        }
        

        private bool EsEmailValido(string _email)
        {
            string patron = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

            return Regex.IsMatch(_email, patron);
        }



    }
}

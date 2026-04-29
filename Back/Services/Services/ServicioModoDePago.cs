using AutoMapper;
using DataAcces.Interfaces;
using Domain.Dto;
using Domain.Enum;
using Domain.Models;
using Services.Interfaces;

namespace Services.Services
{
    public class ServicioModoDePago : IServicioModoDePago
    {
        private readonly IRepositorioModoDePago _repositorioTipoDePago;
        private readonly IMapper _mapper;

        public ServicioModoDePago(IRepositorioModoDePago repositorioTipoDePago, IMapper mapper)
        {
            _repositorioTipoDePago = repositorioTipoDePago;
            _mapper = mapper;
        }

        public ModificarInterfazPagoDto CambiarTipoDePago(ModificarInterfazPagoDto dto)
        {
            dto.Validar();
            ModoDePago modoDePago = ObtenerOCrearModoDePago();
            modoDePago.TipoDePago = dto.TipoDePago;
            _repositorioTipoDePago.Update(modoDePago);

            return _mapper.Map<ModificarInterfazPagoDto>(modoDePago);
        }

        public ModificarInterfazPagoDto ObtenerModoDePago()
        {
            ModoDePago modoDePago = ObtenerOCrearModoDePago();
            return _mapper.Map<ModificarInterfazPagoDto>(modoDePago);
        }

        private ModoDePago ObtenerOCrearModoDePago()
        {
            ModoDePago? modoDePago = _repositorioTipoDePago.GetAll().FirstOrDefault();
            if (modoDePago != null)
            {
                return modoDePago;
            }

            modoDePago = new ModoDePago(TiposDePago.ConPago);
            return _repositorioTipoDePago.Add(modoDePago);
        }
    }
}

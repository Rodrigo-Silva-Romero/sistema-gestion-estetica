using AutoMapper;
using DataAcces.Interfaces;
using Domain.Dto;
using Domain.Dto.FiltrosDto;
using Domain.Models;
using Services.Exceptions;
using Services.Interfaces;

namespace Services.Services
{
    public class ServicioEgreso : IServicioEgreso
    {
        private readonly IRepositorioEgreso _repositorioEgreso;
        private readonly IMapper _mapper;

        public ServicioEgreso(IRepositorioEgreso repositorioEgreso, IMapper mapper)
        {
            _repositorioEgreso = repositorioEgreso;
            _mapper = mapper;
        }

        public EgresoDto Add(EgresoDto dto)
        {
            dto.Validar();
            Egreso nuevoEgreso = _mapper.Map<Egreso>(dto);
            Egreso egreso = _repositorioEgreso.Add(nuevoEgreso);
            return _mapper.Map<EgresoDto>(egreso);
        }

        public List<EgresoDto> GetAll()
        {
            IEnumerable<Egreso> egresos = _repositorioEgreso.GetAll();
            return _mapper.Map<List<EgresoDto>>(egresos);
        }

        public EgresoDto GetById(int id)
        {
            Egreso egreso = _repositorioEgreso.GetById(id);
            if (egreso == null)
            {
                throw new NoExisteException("No se encontro un egreso con ese id");
            }

            return _mapper.Map<EgresoDto>(egreso);
        }

        public void Remove(int id)
        {
            Egreso egreso = _repositorioEgreso.GetById(id);
            if (egreso == null)
            {
                throw new NoExisteException("No se encontro un egreso con ese id");
            }

            _repositorioEgreso.Remove(egreso);
        }

        public List<EgresoDto> FiltrarEgresos(EgresoFiltrosDto filtros)
        {
            var egresos = _repositorioEgreso.FiltrarEgresos(
                filtros.CategoriaEgreso,
                filtros.Fecha);

            return _mapper.Map<List<EgresoDto>>(egresos);
        }

        public (List<EgresoDto> egresos, int total) ObtenerEgresosPaginados(int page, int pageSize)
        {
            var egresos = _repositorioEgreso.ObtenerEgresosPaginados(page, pageSize);
            var total = _repositorioEgreso.ContarEgresos();

            return (_mapper.Map<List<EgresoDto>>(egresos), total);
        }
    }
}

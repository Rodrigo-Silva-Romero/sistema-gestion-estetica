import { useEffect } from 'react';
import { useParams } from 'react-router-dom';
import './confirmarReserva.css'
import { Title } from '../../../components/iu/texts/Title'
import { InfoBox } from '../../../components/iu/shared/InfoBox'
import { MessageError } from '../../../components/iu/messages/MessageError'
import { ButtonSubmit } from '../../../components/iu/buttons/ButtonSubmit'
import { InfoServicio } from '../../../components/reserva/infoServicio/InfoServicio'
import { usePago } from '../../../hooks/usePago';
import { obtenerReservaDeStorage } from '../../../utils/storage/reservaStorage';

export const ConfirmarReserva = () => {
  const { solicitudId } = useParams();
  const reservaEnProceso = obtenerReservaDeStorage();
  const servicio = reservaEnProceso?.servicio;
  const { urlMercadoPago, error, solicitarPago, limpiarEstadoPago } = usePago(solicitudId);

  useEffect(() => {
    limpiarEstadoPago();
  }, []);

  useEffect(() => {
    if (urlMercadoPago) {
      window.location.href = urlMercadoPago;
    }
  }, [urlMercadoPago]);

  if (!reservaEnProceso || Number(reservaEnProceso.solicitudId) !== Number(solicitudId) || !servicio) {
    return (
      <div className='container_page'>
        <Title text={"Confirmación de reserva"} />
        <MessageError error={"No se encontró una solicitud pendiente de pago. Volvé a seleccionar horario y confirmá nuevamente."} />
      </div>
    );
  }

  return (
    <div className='container_page'>
      <Title text={"Confirmación de reserva"} />

      <div className="container_mensaje_confirmacion">
        <InfoBox>
          <p className='mensaje_confirmacion'>
            Revisá los detalles de tu reserva.
            Antes de continuar, seleccioná si querés abonar solo el 30% del valor total del servicio o el 100%.
            Al confirmar tu elección, serás redirigido al flujo de pago configurado para este entorno.
          </p>
        </InfoBox>
      </div>

      <div className='container_info_servicio_confirmacion'>
        <p>Información del servicio</p>
        <InfoServicio servicio={servicio} />
      </div>

      <div className='container_form_confirmacion_monto'>
        <form onSubmit={solicitarPago}>
          <div className='container_opciones_pago'>
            <div className='group_opcion_pago'>
              <input type="radio" name="porcentaje" value="30" defaultChecked />
              <p className='text_opcion_pago'>Pagar 30% del total</p>
            </div>

            <div className='group_opcion_pago'>
              <input type="radio" name="porcentaje" value="100" />
              <p className='text_opcion_pago'>Pagar 100% del total</p>
            </div>
          </div>

          {error && (<MessageError error={error} />)}

          <ButtonSubmit value={"CONFIRMAR Y PAGAR"} btn_variant={"btn_primary"} width_btn='btn_big' />
        </form>
      </div>
    </div>
  )
}

import { useDispatch, useSelector } from 'react-redux';
import { solicitarPagoMercadoPagoThunk } from '../redux/thunks/pagoThunks';
import { resetPagoState, setError } from '../redux/slices/pagoSlice';
import { obtenerReservaDeStorage } from '../utils/storage/reservaStorage';

export const usePago = (solicitudId) => {
    const dispatch = useDispatch();
    const { urlMercadoPago, error } = useSelector((state) => state.pago);

    const solicitarPago = (e) => {
        e.preventDefault();
        const form = e.target;
        const porcentaje = +form.porcentaje.value;
        const reservaEnProceso = obtenerReservaDeStorage();

        if (!reservaEnProceso || Number(reservaEnProceso.solicitudId) !== Number(solicitudId)) {
            dispatch(setError("No se encontró una solicitud válida para procesar el pago."));
            return;
        }

        dispatch(solicitarPagoMercadoPagoThunk({
            solicitudId: Number(solicitudId),
            porcentaje,
        }));
    };

    const limpiarEstadoPago = () => {
        dispatch(resetPagoState());
    };

    return {
        urlMercadoPago,
        error,
        solicitarPago,
        limpiarEstadoPago,
    };
}

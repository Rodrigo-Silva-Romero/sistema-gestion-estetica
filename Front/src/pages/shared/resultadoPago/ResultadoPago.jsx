import { useEffect, useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { confirmarRetornoPago } from '../../../services/pagoService';
import { limpiarReservaEnStorage, obtenerReservaDeStorage } from '../../../utils/storage/reservaStorage';
import { useAuth } from '../../../hooks/useAuth';
import './resultadoPago.css';

const estadoPorRuta = {
  exitoso: "approved",
  pendiente: "pending",
  error: "rejected",
};

const contenidoPorEstado = {
  approved: {
    badge: "Pago confirmado",
    title: "La reserva quedó agendada con éxito",
    description: "El pago fue validado y la reserva ya quedó registrada en el sistema.",
    variant: "success",
  },
  pending: {
    badge: "Pago pendiente",
    title: "La reserva todavía no se confirmó",
    description: "El pago quedó en estado pendiente. Mientras tanto, el horario se mantiene retenido hasta el vencimiento de la solicitud.",
    variant: "pending",
  },
  rejected: {
    badge: "Pago rechazado",
    title: "No se pudo confirmar la reserva",
    description: "El pago fue rechazado y la reserva no quedó creada. Podés reintentar el pago mientras la solicitud siga vigente.",
    variant: "error",
  },
};

const formatearFecha = (fecha) => {
  if (!fecha) {
    return null;
  }

  const fechaLocal = new Date(`${fecha}T00:00:00`);
  return Number.isNaN(fechaLocal.getTime())
    ? fecha
    : fechaLocal.toLocaleDateString('es-UY');
};

const formatearHora = (hora) => {
  if (!hora) {
    return null;
  }

  return String(hora).slice(0, 5);
};

export const ResultadoPago = () => {
  const { estado } = useParams();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { usuario } = useAuth();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [resultado, setResultado] = useState(null);
  const reservaEnProceso = obtenerReservaDeStorage();
  const estadoNormalizado = estadoPorRuta[estado] || "pending";
  const estadoActual = resultado?.status || estadoNormalizado;
  const contenidoEstado = contenidoPorEstado[estadoActual] || contenidoPorEstado.pending;
  const detallesReserva = [
    { label: "Servicio", value: reservaEnProceso?.servicio?.nombre },
    { label: "Fecha", value: formatearFecha(reservaEnProceso?.fecha) },
    { label: "Hora", value: formatearHora(reservaEnProceso?.hora) },
  ].filter((detalle) => Boolean(detalle.value));

  useEffect(() => {
    const confirmar = async () => {
      try {
        const paymentId = searchParams.get("payment_id") || searchParams.get("collection_id");
        const response = await confirmarRetornoPago({
          paymentId: paymentId ? Number(paymentId) : null,
          preferenceId: searchParams.get("preferenceId") || searchParams.get("preference_id"),
          externalReference: searchParams.get("externalReference") || searchParams.get("external_reference"),
          status: searchParams.get("status") || estadoNormalizado,
          demo: searchParams.get("demo") === "1",
        });

        setResultado(response);

        if (response.status === "approved") {
          limpiarReservaEnStorage();
        }
      } catch (err) {
        setError(err.message || "No se pudo validar el pago.");
      } finally {
        setLoading(false);
      }
    };

    confirmar();
  }, [searchParams, estadoNormalizado]);

  const volverAlInicio = () => {
    if (usuario?.rolUsuario === "Administrador") {
      navigate("/admin/inicio");
      return;
    }

    if (usuario?.rolUsuario === "Cliente") {
      navigate("/cliente/inicio");
      return;
    }

    navigate("/inicio");
  };

  const reintentarPago = () => {
    const solicitudId = reservaEnProceso?.solicitudId;
    if (!solicitudId) {
      volverAlInicio();
      return;
    }

    if (usuario?.rolUsuario === "Cliente") {
      navigate(`/cliente/confirmar-reserva/${solicitudId}`);
      return;
    }

    navigate(`/confirmar-reserva/${solicitudId}`);
  };

  return (
    <div className="resultado_pago_page">
      <div className="resultado_pago_card">
        <h1 className="resultado_pago_title">Resultado del pago</h1>

        {loading && <p className="resultado_pago_text">Validando el estado del pago...</p>}

        {!loading && error && <p className="resultado_pago_error">{error}</p>}

        {!loading && !error && resultado && (
          <>
            <div className={`resultado_pago_status ${contenidoEstado.variant}`}>
              <p className="resultado_pago_badge">{contenidoEstado.badge}</p>
              <h2 className="resultado_pago_heading">{contenidoEstado.title}</h2>
              <p className="resultado_pago_text">{contenidoEstado.description}</p>
            </div>

            <div className="resultado_pago_summary">
              {resultado.reservaId > 0 && (
                <p className="resultado_pago_text">
                  Reserva registrada con el identificador <strong>#{resultado.reservaId}</strong>.
                </p>
              )}
              <p className="resultado_pago_text">Estado del pago: <strong>{resultado.status}</strong></p>
              <p className="resultado_pago_text">Estado de la reserva: <strong>{resultado.nombreEstadoDePago}</strong></p>
            </div>

            {detallesReserva.length > 0 && (
              <div className="resultado_pago_details">
                {detallesReserva.map((detalle) => (
                  <div key={detalle.label} className="resultado_pago_detail_item">
                    <span className="resultado_pago_detail_label">{detalle.label}</span>
                    <strong className="resultado_pago_detail_value">{detalle.value}</strong>
                  </div>
                ))}
              </div>
            )}
          </>
        )}

        <div className="resultado_pago_actions">
          {estado !== "exitoso" && reservaEnProceso?.solicitudId && (
            <button type="button" className="resultado_pago_button secondary" onClick={reintentarPago}>
              Reintentar pago
            </button>
          )}

          <button type="button" className="resultado_pago_button" onClick={volverAlInicio}>
            Volver al inicio
          </button>
        </div>
      </div>
    </div>
  );
};

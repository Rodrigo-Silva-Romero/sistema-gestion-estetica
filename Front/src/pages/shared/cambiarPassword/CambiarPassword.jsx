import './cambiarPassword.css'
import '../../page.css'
import { useRef, useEffect } from 'react';
import { Title } from '../../../components/iu/texts/Title'
import { FormularioCambiarPassword } from '../../../components/usuario/formularios/FormularioCambiarPassword'
import { Modal } from '../../../components/iu/messages/Modal';
import { useUsuarios } from '../../../hooks/useUsuarios';
import { useAuth } from '../../../hooks/useAuth';
import { useNavigate } from 'react-router-dom';

export const CambiarPassword = () => {
  const { error, successMessage, cambiarContrasena, limpiarMensajeExito } = useUsuarios();
  const { usuario } = useAuth();
  const navigate = useNavigate();
  const formRef = useRef(null);
  const esDemo = usuario?.isDemo === true;

  useEffect(() => {
    if (formRef.current) {
      formRef.current.reset();
    }
  }, [successMessage])

  useEffect(() => {
    if (formRef.current) {
      formRef.current.reset();
    }
  }, []);

  return (
    <div className='container_page'>

      <Title text={"Configuración de contraseña"} />

      {esDemo ? (
        <Modal mensaje={"La cuenta demo no permite cambiar la contraseña."} alCerrar={() => navigate(-1)} textoCerrar={"Entendido"} />
      ) : (
        <FormularioCambiarPassword modificarContrasena={cambiarContrasena} formRef={formRef} error={error} />
      )}

      {successMessage && (
        <Modal mensaje={successMessage} alCerrar={limpiarMensajeExito} />
      )}
    </div>
  )
}

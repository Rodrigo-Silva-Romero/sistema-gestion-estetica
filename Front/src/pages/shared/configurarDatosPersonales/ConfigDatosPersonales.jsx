import '../../page.css'
import './configurarDatosPersonales.css'
import { useUsuarios } from '../../../hooks/useUsuarios';
import { FormularioDatosPersonales } from '../../../components/usuario/formularios/FormularioDatosPersonales';
import { Modal } from '../../../components/iu/messages/Modal';
import { useRef, useEffect } from 'react';
import { Title } from '../../../components/iu/texts/Title'
import { useAuth } from '../../../hooks/useAuth';
import { useNavigate } from 'react-router-dom';

export const ConfigDatosPersonales = () => {
  const { error, perfilActual, loadingPerfil, successMessage, cambiarDatosPersonales, limpiarMensajeExito, obtenerPerfilUsuario } = useUsuarios();
  const { usuario } = useAuth();
  const navigate = useNavigate();
  const idUsuarioAut = usuario?.idUsuario || null;
  const esDemo = usuario?.isDemo === true || perfilActual?.email?.toLowerCase() === 'google.demo@gmail.com';

  const formRef = useRef(null);

  useEffect(() => {
    if (idUsuarioAut) {
      obtenerPerfilUsuario(idUsuarioAut);
    }
  }, [idUsuarioAut]);

  const nombreCompleto = [perfilActual?.nombre, perfilActual?.apellido].filter(Boolean).join(' ');
  const formKey = perfilActual
    ? `${perfilActual.id}-${perfilActual.nombre}-${perfilActual.apellido}-${perfilActual.celular || ''}`
    : 'perfil-sin-datos';

  return (
    <div className='container_page'>

      <Title text={"Configuración de datos personales"} />

      {perfilActual && (
        <section className='perfil_actual'>
          <p className='perfil_actual_label'>Cuenta actual</p>
          <p className='perfil_actual_nombre'>{nombreCompleto || "Sin nombre configurado"}</p>
          <p className='perfil_actual_dato'>{perfilActual.email}</p>
          <p className='perfil_actual_dato'>{perfilActual.nombreTipoUsuario || perfilActual.tipoUsuario}</p>
        </section>
      )}

      {loadingPerfil && <p className='perfil_actual_dato'>Cargando datos actuales...</p>}

      {esDemo ? (
        <Modal mensaje={"La cuenta demo no permite modificar datos personales."} alCerrar={() => navigate(-1)} textoCerrar={"Entendido"} />
      ) : (
        <FormularioDatosPersonales key={formKey} onSubmit={cambiarDatosPersonales} formRef={formRef} error={error} perfil={perfilActual} />
      )}

      {successMessage && (
        
        <Modal mensaje={successMessage} alCerrar={limpiarMensajeExito} />
      )}
    </div>
  )
}

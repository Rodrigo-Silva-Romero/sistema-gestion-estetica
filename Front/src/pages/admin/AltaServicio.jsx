import React from 'react'
import '../page.css'
import { useServicios } from '../../hooks/useServicios';
import { useRef, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { FormularioAltaServicio } from '../../components/servicio/formularios/FormularioAltaServicio';
import { Modal } from '../../components/iu/messages/Modal';
import {Title} from '../../components/iu/texts/Title'

export const AltaServicio = () => {

  const { crearServicio, successMessage, limpiarMensajeExito, error } = useServicios();
  const formRef = useRef(null);
  const navigate = useNavigate();

  useEffect(() => {
    if (successMessage) {
      formRef.current.reset();
    }
  }, [successMessage]);

  const redirectGestionServicios = () => {
    limpiarMensajeExito();
    navigate('/admin/gestion-servicios');
  };

  return (
    <div className='container_page'>

      <Title text={"Agregar servicio"}/>

      <FormularioAltaServicio crearServicio={crearServicio} formRef={formRef} error={error} />

      {successMessage && (
        <Modal
          mensaje={`${successMessage}. Podés cargar otro servicio o ir al listado.`}
          alCerrar={limpiarMensajeExito}
          textoCerrar={"Agregar otro"}
          onConfirmar={redirectGestionServicios}
          textoConfirmar={"Ver servicios"}
        />
      )}

    </div>
  )
}

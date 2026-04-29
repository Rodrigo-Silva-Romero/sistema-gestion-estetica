import React from 'react'
import { useRef, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { FormularioAltaEgreso } from '../../components/egresos/formularios/FormularioAltaEgreso';
import { Title } from '../../components/iu/texts/Title';
import { Modal } from '../../components/iu/messages/Modal';
import {useEgresos} from '../../hooks/useEgresos'


export const AltaEgreso = () => {
  const { crearEgreso, successMessage, limpiarMensajeExito, error } = useEgresos();
  const formRef = useRef(null);
  const navigate = useNavigate();

  useEffect(() => {
    if (successMessage) {
      formRef.current.reset();
    }
  }, [successMessage]);

  const redirectGestionEgresos = () => {
    limpiarMensajeExito();
    navigate('/admin/gestion-egresos');
  };

  return (
    <div className='container_page'>

      <Title text={"Agregar Egreso"} />

      <FormularioAltaEgreso crearEgreso={crearEgreso} formRef={formRef} error={error} />

      {successMessage && (
        <Modal
          mensaje={`${successMessage}. Podés cargar otro egreso o ir al listado.`}
          alCerrar={limpiarMensajeExito}
          textoCerrar={"Agregar otro"}
          onConfirmar={redirectGestionEgresos}
          textoConfirmar={"Ver egresos"}
        />
      )}

    </div>
  )
}

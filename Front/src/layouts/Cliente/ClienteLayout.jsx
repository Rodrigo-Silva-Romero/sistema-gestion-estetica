import React from 'react'
import { HeaderCliente } from './HeaderCliente'
import { Footer } from '../Footer'
import { Outlet } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { useEffect } from 'react';
import { useUsuarios } from '../../hooks/useUsuarios';

export const ClienteLayout = () => {
  const { cerrarSesion, usuario } = useAuth();
  const rol = usuario?.rolUsuario || null;
  const idUsuarioAut = usuario?.idUsuario || null;
  const { perfilActual, obtenerPerfilUsuario } = useUsuarios();

  useEffect(() => {
    obtenerPerfilUsuario(idUsuarioAut);
  }, [idUsuarioAut]);

  return (
    <>
      <HeaderCliente idUsuario={idUsuarioAut} perfil={perfilActual} cerrarSesion={cerrarSesion} />
      <main className="container">
        <Outlet />
      </main>
      <Footer tipoUsuario={rol} />
    </>

  )
}

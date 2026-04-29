import { urlBaseService } from "./urlBaseService";
const {urlBase} = urlBaseService();

export async function getUsuarioPorId(id, token) {
  const response = await fetch(`${urlBase}api/Usuario/${id}`, {
    method: 'GET',
    headers: {
      "Authorization": `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
  });

  if (!response.ok) {
    let customMessage = "Servidor fuera de servicio";

    switch (response.status) {
      case 400:
      case 403:
      case 404:
        customMessage = await response.text();
        break;
    }

    throw {
      status: response.status,
      message: customMessage,
    };
  }

  return await response.json();
}

export async function updatePassword({ passwordActual, nuevaPassword },token) {

  const response = await fetch(`${urlBase}api/Usuario/cambiar-password`, {
    method: 'PATCH',
    credentials: 'include',
    headers: {
      "Authorization": `Bearer ${token}`,
      'Content-Type': 'application/json',
      },
    body: JSON.stringify({ passwordActual, nuevaPassword }),
  });

  if (!response.ok) {
    let customMessage = "Servidor fuera de servicio";

    switch (response.status) {
      case 404:
        customMessage = await response.text();
        break;
      case 403:
        customMessage = await response.text();
        break;
      case 400:
        customMessage = await response.text();
        break;
    }

    throw {
      status: response.status,
      message: customMessage,
    };
  }
  return await response.text();
}

export async function solicitarCodigo(email) {

  const response = await fetch(`${urlBase}api/Usuario/solicitar-codigo`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ email }),
  });

  if (!response.ok) {
    let customMessage = "Servidor fuera de servicio";

    switch (response.status) {
      case 404:
        customMessage = await response.text();
        break;
    }

    throw {
      status: response.status,
      message: customMessage,
    };
  }

  return await response.text();
}

export async function recuperarPassword({ email, codigo, nuevaPassword }) {

  const response = await fetch(`${urlBase}api/Usuario/olvido-password`, {
    method: 'PATCH',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ email, codigo, nuevaPassword }),
  });

  if (!response.ok) {
    let customMessage = "Servidor fuera de servicio";

    switch (response.status) {
      case 404:
        customMessage = await response.text();
        break;
      case 422:
        customMessage = await response.text();
        break;
    }

    throw {
      status: response.status,
      message: customMessage,
    };
  }
  return await response.text();
}

export async function updateDatosPersonales(datosPersonales,token) {

  const response = await fetch(`${urlBase}api/Usuario/datos-personales`, {
    method: 'PUT',
   
    headers: {
     "Authorization": `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    
    body: JSON.stringify(datosPersonales),
  });

  if (!response.ok) {
    let customMessage = "Servidor fuera de servicio";

    switch (response.status) {
      case 404:
        customMessage = await response.text();
        break;
      case 422:
        customMessage = await response.text();
        break;
      case 409:
        customMessage = await response.text();
        break;
      case 403:
        customMessage = await response.text();
        break;
    }

    throw {
      status: response.status,
      message: customMessage,
    };
  }
  return await response.json();

}

import { createAsyncThunk } from '@reduxjs/toolkit';
import { loginUser, registroUser, logout,loginConGoogle, loginConGoogleDemo } from '../../services/authService';
import { clearClienteSeleccionado } from '../../redux/slices/clientesSlice'; // ruta según tu proyecto

export const loginUserThunk = createAsyncThunk(
  'auth/loginUser',
  async (datosAuth, thunkAPI) => {
    try {
      if (datosAuth.useDemoGoogle) {
        const response = await loginConGoogleDemo();
        return response;
      }

      if (datosAuth.tokenGoogle) {
        const response = await loginConGoogle(datosAuth.tokenGoogle);
        return response;
      }

      const response = await loginUser(datosAuth);
      return response;
    } catch (error) {

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

export const registroUserThunk = createAsyncThunk(
  'auth/registroUser',
  async (datos, thunkAPI) => {
    try {

      const response = await registroUser(datos);
      return response;

    } catch (error) {
      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);


export const logoutThunk = createAsyncThunk(
  'auth/logout',
  async (_, thunkAPI) => {
    try {
      const response = await logout();
      thunkAPI.dispatch(clearClienteSeleccionado()); // limpia el cliente seleccionado
      return response;

    } catch (error) {

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

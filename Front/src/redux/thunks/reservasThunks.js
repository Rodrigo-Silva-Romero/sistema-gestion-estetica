import { createAsyncThunk } from '@reduxjs/toolkit';
import { createReserva, createReservaPendientePago, deleteReserva, reagendarReserva, getAllReserva, getByIdReserva, getReservasByIdCliente, getByFilter, getAvailableTimes, getReservasByDate, ModifyPaymentStatus } from '../../services/reservasService';
import { obtenerToken } from '../../utils/storage/authStorage';
import { logoutThunk } from '../thunks/authThunks';


export const createReservaThunk = createAsyncThunk(
  'reservas/crearReserva',
  async (nuevaReserva, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await createReserva(nuevaReserva, token);
      return response;

    } catch (error) {
      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue({
        status: error.status,
        message: error.message,
      });//pasa el error al slice

    }
  }
);

export const createReservaPendientePagoThunk = createAsyncThunk(
  'reservas/crearReservaPendientePago',
  async (nuevaReserva, thunkAPI) => {
    try {
      const response = await createReservaPendientePago(nuevaReserva);
      return response;
    } catch (error) {
      return thunkAPI.rejectWithValue({
        status: error.status,
        message: error.message,
      });
    }
  }
);

export const deleteReservaThunk = createAsyncThunk(
  'reservas/deleteReserva',
  async (idReserva, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await deleteReserva(idReserva, token);

      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

export const reagendarReservaThunk = createAsyncThunk(
  'reservas/reagendarReserva',
  async (datoDeReagenda, thunkAPI) => {
    try {

      const token = obtenerToken();
      const response = await reagendarReserva(datoDeReagenda, token);
      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);

    }
  }
);


export const getAllReservaThunk = createAsyncThunk(
  'reservas/getAll',
  async (_, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await getAllReserva(token);
      return response;

    } catch (error) {

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

export const getByIdReservaThunk = createAsyncThunk(
  'reservas/getById',
  async (id, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await getByIdReserva(id, token);

      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

export const getReservasByIdClienteThunk = createAsyncThunk(
  'reservas/getReservasByIdCliente',
  async (id, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await getReservasByIdCliente(id, token);

      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);


export const getByFilterThunk = createAsyncThunk(
  'reservas/getByFilter',
  async (filtros, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await getByFilter(filtros, token);
      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  });




export const getAvailableTimesThunk = createAsyncThunk(
  'reservas/getAvailableTimes',
  async ({ fecha, duracion }, thunkAPI) => {
    try {

      const response = await getAvailableTimes(fecha, duracion);
      return response;

    } catch (error) {
      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

export const getReservasByDateThunk = createAsyncThunk(
  'reservas/getReservasByDate',
  async (fecha, thunkAPI) => {
    try {
      const token = obtenerToken();
      const response = await getReservasByDate(fecha, token);

      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);


export const ModifyPaymentStatusThunk = createAsyncThunk(
  'reservas/ModifyPaymentStatus',
  async (PaymentStatus, thunkAPI) => {
    try {
      const token = obtenerToken();

      const response = await ModifyPaymentStatus(PaymentStatus, token);

      return response;

    } catch (error) {

      if (error.status === 401) {
        thunkAPI.dispatch(logoutThunk());
        return;
      }

      return thunkAPI.rejectWithValue(error.message);//pasa el error al slice

    }
  }
);

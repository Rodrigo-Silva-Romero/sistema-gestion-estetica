import { createSlice } from '@reduxjs/toolkit';
import { solicitarPagoMercadoPagoThunk } from '../thunks/pagoThunks';


const initialState = {
    urlMercadoPago:null,
    error: null,
};

const pagoSlice = createSlice({
    name: 'pago',
    initialState,
    reducers: {
        setError: (state, action) => {
            state.error = action.payload;
        },
        resetPagoState: (state) => {
            state.urlMercadoPago = null;
            state.error = null;
        },
    },
    extraReducers: (builder) => {
        //Cases solicitar pago
        builder
            .addCase(solicitarPagoMercadoPagoThunk.fulfilled, (state, action) => {
                state.error = null;
                const datosDevueltos = action.payload;
                state.urlMercadoPago = datosDevueltos.initPoint || datosDevueltos.sandboxInitPoint;
            })
            .addCase(solicitarPagoMercadoPagoThunk.rejected, (state, action) => {
                state.error = action.payload;
            });
    },
});

export const { setError, resetPagoState } = pagoSlice.actions;
export default pagoSlice.reducer;

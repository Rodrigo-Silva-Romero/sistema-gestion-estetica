import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';

export const AuthRedirect = () => {
    const {usuario, authLoaded} = useAuth();

    if (!authLoaded) {
        return <div>Cargando...</div>;
    }

    if (!usuario) {
        return <Navigate to="/login" />;
    }

    return <Outlet />;
};

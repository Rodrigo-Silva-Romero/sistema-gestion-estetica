import { appConfig } from '../config/appConfig';

export const urlBaseService = () => {
    const urlBase = appConfig.apiUrl.endsWith("/") ? appConfig.apiUrl : `${appConfig.apiUrl}/`;
    return {
        urlBase,
    }
}

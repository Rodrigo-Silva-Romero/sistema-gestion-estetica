const parseBoolean = (value, defaultValue) => {
  if (value === undefined || value === null || value === "") {
    return defaultValue;
  }

  return String(value).toLowerCase() === "true";
};

export const appConfig = {
  apiUrl: (import.meta.env.VITE_API_URL || "http://localhost:5164/").trim(),
  googleClientId: (import.meta.env.VITE_GOOGLE_CLIENT_ID || "").trim(),
  enableDemoGoogle: parseBoolean(import.meta.env.VITE_ENABLE_DEMO_GOOGLE, true),
};

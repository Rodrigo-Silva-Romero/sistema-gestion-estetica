# CTV WAPA

Aplicación web para la administración integral de un negocio de manicura y estética.

El proyecto fue desarrollado como trabajo final de carrera de **Analista en Tecnologías de la Información** y está pensado para cubrir la operativa diaria del negocio: gestión de servicios, reservas, clientas, cobros, publicaciones, egresos y métricas.

La solución está compuesta por tres accesos principales:

- interfaz pública para navegar servicios, galería, contacto, registro e inicio del flujo de reserva;
- interfaz para la clienta, orientada a la reserva y autogestión de turnos;
- interfaz para la administradora, enfocada en la gestión operativa y administrativa del negocio.

## Estructura del repositorio

- `Back`: solución .NET 8 con API, dominio, acceso a datos y servicios.
- `Front`: aplicación React + Vite.
- `Back/WebApi/Infrastructure/DemoDataSeeder.cs`: precarga automática de datos demo.

## Funcionalidades

### Acceso público

- navegación del sitio sin autenticación;
- consulta de servicios por categoría;
- galería de publicaciones;
- formulario de contacto;
- registro de nuevas clientas;
- inicio del flujo de reserva;
- acceso al login tradicional o Google demo.

### Interfaz de la clienta

- autoregistro de cuenta;
- login tradicional con email y contraseña;
- login con Google demo local;
- selección de fecha y horario según disponibilidad real;
- creación de reservas;
- confirmación de reserva con pago del 30% o 100% cuando el modo de pago anticipado está activo;
- visualización de reservas actuales;
- cancelación y reagendado de reservas;
- consulta del estado de pago;
- actualización de datos personales;
- cambio de contraseña;
- solicitud de gift cards.

### Interfaz de la administradora

- login administrativo;
- panel inicial con reservas del día actual y del día siguiente;
- alta manual de reservas;
- alta manual de clientas;
- visualización detallada y modificación de reservas;
- cambio del modo de cobro:
  - pago anticipado con Mercado Pago;
  - pago al finalizar el servicio;
- gestión de servicios y promociones;
- gestión de clientas;
- filtros, listados y paginación en paneles administrativos;
- desactivación o eliminación de clientas según reglas de negocio;
- gestión de días no laborables;
- gestión de egresos;
- carga y administración de publicaciones para galería;
- visualización de estadísticas generales del negocio;
- configuración de datos personales y contraseña para usuarios reales.

## Tecnologías utilizadas

### Frontend

- React 19
- Vite
- Redux Toolkit
- React Router DOM
- Flatpickr
- Moment.js
- CSS por páginas y componentes

### Backend

- ASP.NET Core Web API
- .NET 8
- Entity Framework Core
- SQL Server
- AutoMapper
- JWT
- Google.Apis.Auth
- Mercado Pago SDK
- MailKit / MimeKit
- Hangfire
- Swagger / OpenAPI

## Implementación técnica

### Frontend

- aplicación SPA desarrollada en React;
- consumo desacoplado de la API REST;
- manejo de estado global con Redux Toolkit;
- enrutado con React Router;
- protección de rutas según autenticación y rol;
- persistencia de sesión y datos temporales en storage local;
- flujo de reserva guiado:
  - selección de servicio;
  - selección de fecha y horario;
  - carga de datos de contacto;
  - confirmación de pago cuando corresponde;
- integración de login tradicional y Google demo;
- integración de flujo de pago demo y pantalla de resultado.

### Backend

- arquitectura en capas:
  - `Domain`
  - `DataAcces`
  - `Services`
  - `WebApi`
- API REST construida en ASP.NET Core;
- persistencia con Entity Framework Core y migraciones;
- aplicación automática de migraciones al iniciar la API mediante `Database.Migrate()`;
- patrón repositorio para acceso a datos;
- uso de DTOs para intercambio entre capas;
- mapeo entre entidades y DTOs con AutoMapper;
- autenticación con JWT;
- lógica de negocio de reservas desacoplada en capa de servicios;
- cálculo de disponibilidad a partir de bloques horarios;
- control de días no laborables;
- gestión de estados de pago de reservas;
- flujo de pago con retención temporal de horario:
  - cuando el negocio trabaja con pago anticipado, la reserva no se persiste directamente;
  - primero se crea una solicitud intermedia;
  - mientras la solicitud está vigente, el horario queda bloqueado;
  - la reserva definitiva se crea cuando el pago queda aprobado;
- Hangfire preparado para recordatorios automáticos por email;
  - en la configuración local demo queda desactivado;
- seed automático de datos iniciales de prueba;
- configuración mediante `appsettings`;
- Swagger para documentación e inspección de endpoints.

## Credenciales demo

La aplicación incluye una precarga automática de datos de prueba. Al iniciar la API, si `Features:SeedDemoData` está en `true`, el backend inserta los datos iniciales si no existen:

- servicios de ejemplo;
- modo de pago inicial;
- usuario administrador de prueba;
- usuaria clienta de prueba;
- usuario para login con Google demo.

Credenciales disponibles:

- Administrador: `admin@ctvwapa.com` / `Admin123!`
- Clienta: `cliente@ctvwapa.com` / `Cliente123!`
- Google demo: botón `Ingresar con Google demo`

## Cómo ejecutar el proyecto

### Requisitos

- Visual Studio 2022 o similar
- .NET 8 SDK
- Node.js 20 o superior
- SQL Server
- SQL Server Management Studio opcional para inspeccionar la base

### Opción recomendada

1. Abrir `Back/WebApi.sln` en Visual Studio.
2. Ejecutar el proyecto `WebApi`.
3. En otra consola, levantar el frontend:

```powershell
cd Front
copy .env.example .env.local
npm install
npm run dev
```

### Opción por consola

Backend:

```powershell
cd Back
dotnet run --project WebApi/WebApi.csproj
```

Frontend:

```powershell
cd Front
copy .env.example .env.local
npm install
npm run dev
```

## Base de datos local

- La cadena principal está en `ConnectionStrings:DefaultConnection`.
- Por defecto apunta a `Server=localhost`.
- El nombre de la base es `CTVWapaLocal`.
- La API ejecuta `Database.Migrate()` al iniciar, por lo que para uso local no hace falta correr `Update-Database`.
- Los datos demo se cargan al iniciar la API si `Features:SeedDemoData` está en `true`.
- No hace falta correr scripts SQL adicionales para probar la aplicación.

Si se quiere inspeccionar la base en SQL Server Management Studio, conectarse a `localhost` y buscar `CTVWapaLocal` dentro de `Databases`.

## URLs locales

- Frontend: `http://localhost:5173`
- API: `http://localhost:5164`
- Swagger: `http://localhost:5164/swagger`

## Configuración demo

El proyecto está preparado para que pueda probarse sin configurar servicios externos:

- Google funciona en modo demo local por defecto;
- Mercado Pago funciona en modo demo local por defecto;
- Hangfire y envío real de emails quedan desactivados por configuración;
- el backend crea la base con migraciones automáticas;
- el backend crea los datos demo automáticamente.

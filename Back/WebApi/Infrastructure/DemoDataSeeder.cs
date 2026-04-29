using DataAcces.Repositories;
using Domain.Enum;
using Domain.Models;
using Microsoft.Extensions.Configuration;
using Services.Security;

namespace WebApi.Infrastructure
{
    public static class DemoDataSeeder
    {
        public static void Seed(Contexto context, IConfiguration configuration)
        {
            SeedServicios(context);
            SeedModoDePago(context);
            SeedUsuarios(context, configuration);
        }

        private static void SeedServicios(Contexto context)
        {
            if (context.Servicios.Any())
            {
                return;
            }

            var servicios = new[]
            {
                new Servicio("Soft Gel", "Extensión liviana con terminación natural y duradera.", 1650, 0, DisponibilidadServicio.Activo, CategoriaServicio.Unias, 120),
                new Servicio("Lifting de pestañas", "Curvatura y definición con acabado natural.", 1300, 0, DisponibilidadServicio.Activo, CategoriaServicio.Pestanias, 80),
                new Servicio("Perfilado de cejas", "Diseño y definición adaptados al rostro.", 850, 0, DisponibilidadServicio.Activo, CategoriaServicio.Cejas, 40),
                new Servicio("Spa de pies", "Tratamiento completo con exfoliación e hidratación.", 1450, 10, DisponibilidadServicio.Activo, CategoriaServicio.Pies, 90),
                new Servicio("Promo manos + cejas", "Combo de servicios frecuente para mostrar el flujo de promos.", 2100, 15, DisponibilidadServicio.Activo, CategoriaServicio.Promo, 150)
            };

            context.Servicios.AddRange(servicios);
            context.SaveChanges();
        }

        private static void SeedModoDePago(Contexto context)
        {
            if (context.ModoDePago.Any())
            {
                return;
            }

            context.ModoDePago.Add(new ModoDePago(TiposDePago.ConPago));
            context.SaveChanges();
        }

        private static void SeedUsuarios(Contexto context, IConfiguration configuration)
        {
            string adminEmail = configuration["Demo:AdminEmail"] ?? "admin@ctvwapa.com";
            string adminPassword = configuration["Demo:AdminPassword"] ?? "Admin123!";
            string clientEmail = configuration["Demo:ClientEmail"] ?? "cliente@ctvwapa.com";
            string clientPassword = configuration["Demo:ClientPassword"] ?? "Cliente123!";
            const string legacyGoogleEmail = "google.demo@ctvwapa.local";
            const string legacyGoogleEmailFallback = "google.demo.legacy@ctvwapa.com";
            string googleEmail = configuration["Demo:GoogleEmail"] ?? "google.demo@gmail.com";

            if (!context.Usuarios.Any(u => u.Email == adminEmail))
            {
                context.Usuarios.Add(new Administrador(
                    adminEmail,
                    PasswordManager.HashPassword(adminPassword),
                    "Admin",
                    "Demo",
                    TipoUsuario.Administrador));
            }

            if (!context.Usuarios.Any(u => u.Email == clientEmail))
            {
                context.Usuarios.Add(new Cliente(
                    clientEmail,
                    PasswordManager.HashPassword(clientPassword),
                    "Clienta",
                    "Demo",
                    new DateTime(1997, 5, 14),
                    "099123456",
                    true,
                    true,
                    DateTime.UtcNow.Date,
                    TipoUsuario.Cliente));
            }

            Usuario? legacyGoogleUser = context.Usuarios.FirstOrDefault(u => u.Email == legacyGoogleEmail);
            if (legacyGoogleUser != null)
            {
                legacyGoogleUser.Email = context.Usuarios.Any(u => u.Email == googleEmail)
                    ? legacyGoogleEmailFallback
                    : googleEmail;
            }

            if (!context.Usuarios.Any(u => u.Email == googleEmail))
            {
                context.Usuarios.Add(new Cliente
                {
                    Email = googleEmail,
                    Password = string.Empty,
                    Nombre = "Google",
                    Apellido = "Demo",
                    TipoUsuario = TipoUsuario.Cliente,
                    Activo = true
                });
            }

            context.SaveChanges();
        }
    }
}

using DataAcces.Interfaces;
using DataAcces.Interfaces.CRUD;
using DataAcces.Repositories;
using DataAccess.Interfaces;
using Domain.Models;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Services.Interfaces;
using Services.Services;
using System.Text;
using WebApi.Infrastructure;

namespace WebApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var configuration = builder.Configuration;
            string connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? configuration.GetConnectionString("StringConection")
                ?? throw new InvalidOperationException("No se encontró la connection string configurada.");

            builder.Services.AddDbContext<Contexto>(options =>
            {
                options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly("WebApi"));
            });

            builder.Services.AddScoped<DbContext>(serviceProvider => serviceProvider.GetRequiredService<Contexto>());

            builder.Services.AddScoped(typeof(IRepositorioServicio), typeof(RepositorioServicio));
            builder.Services.AddScoped(typeof(IServicioServicio), typeof(ServicioServicio));
            builder.Services.AddScoped(typeof(IRepositorioUsuario), typeof(RepositorioUsuario));
            builder.Services.AddScoped(typeof(IServicioUsuario), typeof(ServicioUsuario));
            builder.Services.AddScoped(typeof(IRepositorioAgenda), typeof(RepositorioAgenda));
            builder.Services.AddScoped(typeof(IRepositorioBloqueHorario), typeof(RepositorioBloqueHorario));
            builder.Services.AddScoped(typeof(IServicioAutenticacion), typeof(ServicioAutenticacion));
            builder.Services.AddScoped(typeof(IRepositorioEgreso), typeof(RepositorioEgreso));
            builder.Services.AddScoped(typeof(IServicioEgreso), typeof(ServicioEgreso));
            builder.Services.AddScoped(typeof(IServicioEstadistica), typeof(ServicioEstadstica));
            builder.Services.AddScoped(typeof(IServicioPublicacion), typeof(ServicioPublicacion));
            builder.Services.AddScoped(typeof(IRepositorioPublicacion), typeof(RepositorioPublicacion));
            builder.Services.AddScoped(typeof(IServicioGiftCard), typeof(ServicioGiftCard));
            builder.Services.AddScoped(typeof(IServicioPago), typeof(ServicioPago));
            builder.Services.AddScoped(typeof(IRepositorioPago), typeof(RepositorioPago));
            builder.Services.AddScoped(typeof(IRepositorioReservaPendientePago), typeof(RepositorioReservaPendientePago));
            builder.Services.AddScoped(typeof(IServicioModoDePago), typeof(ServicioModoDePago));
            builder.Services.AddScoped(typeof(IRepositorioModoDePago), typeof(RepositorioModoDePago));
            builder.Services.AddScoped(typeof(IRepositorioReserva), typeof(RepositorioReserva));
            builder.Services.AddScoped(typeof(IServicioReserva), typeof(ServicioReserva));
            builder.Services.AddScoped(typeof(IRepositorioDiaNoLaborable), typeof(RepositorioDiaNoLaborable));
            builder.Services.AddScoped(typeof(IServicioDiaNoLaborable), typeof(ServicioDiaNoLaborable));
            builder.Services.AddScoped(typeof(IServicioEmail), typeof(ServicioEmail));
            builder.Services.AddSingleton<IServicioCodigo, ServicioCodigo>();
            builder.Services.AddScoped(typeof(IServicioContacto), typeof(ServicioContacto));

            builder.Services.AddAutoMapper(_ => { }, AppDomain.CurrentDomain.GetAssemblies());
            builder.Services.AddHttpContextAccessor();

            string frontendBaseUrl = (configuration["Frontend:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
            string[] corsOrigins =
            {
                frontendBaseUrl,
                "http://localhost:5173"
            };

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("PermitirFrontendLocal", policy =>
                {
                    policy.WithOrigins(corsOrigins.Distinct().ToArray())
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            string claveSecreta = configuration.GetValue<string>("ClaveSecreta:Clave")
                ?? throw new InvalidOperationException("No se configuró la clave secreta JWT.");
            byte[] claveBytes = Encoding.UTF8.GetBytes(claveSecreta);

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(claveBytes),
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidIssuer = "https://servidor_seguridad",
                    ValidateAudience = true,
                    ValidAudience = "https://servidor_protegido",
                    RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role",
                    ClockSkew = TimeSpan.Zero
                };
            });

            bool enableHangfire = configuration.GetValue<bool>("Features:EnableHangfire");

            if (enableHangfire)
            {
                builder.Services.AddHangfire(config =>
                {
                    config.UseSqlServerStorage(connectionString);
                });

                builder.Services.AddHangfireServer();
            }

            builder.Services.AddAuthorization(options =>
            {
                options.DefaultPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "CTV WAPA API",
                    Version = "v1"
                });

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Ingresá el token JWT como: Bearer {token}"
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            string? mercadoPagoToken = configuration["MercadoPago:AccessToken"];
            if (!string.IsNullOrWhiteSpace(mercadoPagoToken))
            {
                MercadoPago.Config.MercadoPagoConfig.AccessToken = mercadoPagoToken;
            }

            var app = builder.Build();

            using (IServiceScope scope = app.Services.CreateScope())
            {
                Contexto contexto = scope.ServiceProvider.GetRequiredService<Contexto>();
                contexto.Database.Migrate();

                if (configuration.GetValue<bool>("Features:SeedDemoData"))
                {
                    DemoDataSeeder.Seed(contexto, configuration);
                }
            }

            app.UseSwagger();
            app.UseSwaggerUI();

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseCors("PermitirFrontendLocal");
            app.UseAuthentication();
            app.UseAuthorization();

            if (enableHangfire)
            {
                app.UseHangfireDashboard();
            }

            app.MapControllers();
            app.Run();
        }
    }
}

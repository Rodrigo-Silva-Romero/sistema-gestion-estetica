using Domain.Models;
using Microsoft.EntityFrameworkCore;


namespace DataAcces.Repositories
{
    public class Contexto : DbContext
    {
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Servicio> Servicios { get; set; }
        public DbSet<Egreso> Egresos { get; set; }
        public DbSet<Pago> Pagos { get; set; }
        public DbSet<Publicacion> Publicaciones { get; set; }
        public DbSet<Reserva> Reservas { get; set; }
        public DbSet<ReservaPendientePago> ReservasPendientesPago { get; set; }
        public DbSet<Agenda> Agenda { get; set; }
        public DbSet<BloqueHorario> BloqueHorario { get; set; }
        public DbSet<DiaNoLaborable> DiaNoLaborables { get; set; }
        public DbSet<ModoDePago> ModoDePago { get; set; }

        public Contexto(DbContextOptions options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Usuario>()
                .HasDiscriminator<TipoUsuario>("TipoUsuario")
                .HasValue<Cliente>(TipoUsuario.Cliente)
                .HasValue<Administrador>(TipoUsuario.Administrador);

            modelBuilder.Entity<Pago>()
                .Property(p => p.Monto)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Pago>()
                .HasOne(p => p.Reserva)
                .WithMany(r => r.Pagos)
                .HasForeignKey(p => p.ReservaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ReservaPendientePago>()
                .HasOne(r => r.Cliente)
                .WithMany()
                .HasForeignKey(r => r.ClienteId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ReservaPendientePago>()
                .HasOne(r => r.Servicio)
                .WithMany()
                .HasForeignKey(r => r.ServicioId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ReservaPendientePago>()
                .HasOne(r => r.Reserva)
                .WithMany()
                .HasForeignKey(r => r.ReservaId)
                .OnDelete(DeleteBehavior.NoAction);

            base.OnModelCreating(modelBuilder);
        }
    }
}

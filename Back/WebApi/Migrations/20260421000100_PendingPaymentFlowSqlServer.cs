using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApi.Migrations
{
    [DbContext(typeof(DataAcces.Repositories.Contexto))]
    [Migration("20260421000100_PendingPaymentFlowSqlServer")]
    public partial class PendingPaymentFlowSqlServer : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReservaId",
                table: "Pagos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ReservasPendientesPago",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HoraInicio = table.Column<TimeSpan>(type: "time", nullable: false),
                    HoraFin = table.Column<TimeSpan>(type: "time", nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    NombreCliente = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ApellidoCliente = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmailCliente = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CelularCliente = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ServicioId = table.Column<int>(type: "int", nullable: false),
                    PrecioTotal = table.Column<double>(type: "float", nullable: false),
                    ReservaId = table.Column<int>(type: "int", nullable: true),
                    PorcentajeSeleccionado = table.Column<int>(type: "int", nullable: true),
                    PreferenceId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExternalReference = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EstadoPago = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EsDemo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiraUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservasPendientesPago", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReservasPendientesPago_Reservas_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "Reservas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ReservasPendientesPago_Servicios_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Servicios",
                        principalColumn: "ServicioId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReservasPendientesPago_Usuarios_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_ReservaId",
                table: "Pagos",
                column: "ReservaId");

            migrationBuilder.CreateIndex(
                name: "IX_ReservasPendientesPago_ClienteId",
                table: "ReservasPendientesPago",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_ReservasPendientesPago_ReservaId",
                table: "ReservasPendientesPago",
                column: "ReservaId");

            migrationBuilder.CreateIndex(
                name: "IX_ReservasPendientesPago_ServicioId",
                table: "ReservasPendientesPago",
                column: "ServicioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Reservas_ReservaId",
                table: "Pagos",
                column: "ReservaId",
                principalTable: "Reservas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Reservas_ReservaId",
                table: "Pagos");

            migrationBuilder.DropTable(
                name: "ReservasPendientesPago");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_ReservaId",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "ReservaId",
                table: "Pagos");
        }
    }
}

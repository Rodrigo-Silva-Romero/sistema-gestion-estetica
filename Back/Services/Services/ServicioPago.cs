using DataAcces.Interfaces;
using DataAccess.Interfaces;
using Domain.Dto;
using Domain.Enum;
using Domain.Exceptions;
using Domain.Models;
using MercadoPago.Client.MerchantOrder;
using MercadoPago.Client.Payment;
using MercadoPago.Client.Preference;
using MercadoPago.Resource.Payment;
using MercadoPago.Resource.Preference;
using Microsoft.Extensions.Configuration;
using Services.Exceptions;
using Services.Interfaces;

namespace Services.Services
{
    public class ServicioPago : IServicioPago
    {
        private readonly IRepositorioPago _repoPago;
        private readonly IRepositorioReservaPendientePago _repoReservaPendientePago;
        private readonly IRepositorioAgenda _repoAgenda;
        private readonly IRepositorioDiaNoLaborable _repoDiaNoLaborable;
        private readonly IRepositorioUsuario _repoUsuario;
        private readonly IRepositorioServicio _repoServicio;
        private readonly IServicioReserva _servicioReserva;
        private readonly IConfiguration _cfg;

        public ServicioPago(
            IRepositorioPago repoPago,
            IRepositorioReservaPendientePago repoReservaPendientePago,
            IRepositorioAgenda repoAgenda,
            IRepositorioDiaNoLaborable repoDiaNoLaborable,
            IRepositorioUsuario repoUsuario,
            IRepositorioServicio repoServicio,
            IServicioReserva servicioReserva,
            IConfiguration cfg)
        {
            _repoPago = repoPago;
            _repoReservaPendientePago = repoReservaPendientePago;
            _repoAgenda = repoAgenda;
            _repoDiaNoLaborable = repoDiaNoLaborable;
            _repoUsuario = repoUsuario;
            _repoServicio = repoServicio;
            _servicioReserva = servicioReserva;
            _cfg = cfg;
        }

        public CrearReservaPendientePagoResultadoDto CrearReservaPendiente(CrearReservaDto dto)
        {
            dto.Validar();

            Servicio servicio = ObtenerServicioValido(dto.ServicioId);
            Cliente? cliente = ObtenerClienteSiExiste(dto.ClienteId);
            ValidarFechaReservable(dto.Fecha, dto.HoraInicio);

            TimeSpan horaFin = dto.HoraInicio.Add(TimeSpan.FromMinutes(servicio.TiempoDeDuracionMin));
            ValidarDisponibilidad(dto.Fecha, dto.HoraInicio, horaFin);

            var solicitud = new ReservaPendientePago
            {
                Fecha = dto.Fecha.Date,
                HoraInicio = dto.HoraInicio,
                HoraFin = horaFin,
                ClienteId = cliente?.Id,
                NombreCliente = cliente == null ? dto.NombreCliente : null,
                ApellidoCliente = cliente == null ? dto.ApellidoCliente : null,
                EmailCliente = cliente == null ? dto.EmailCliente : null,
                CelularCliente = cliente == null ? dto.CelularCliente : null,
                ServicioId = servicio.ServicioId,
                PrecioTotal = servicio.ObtenerPrecio(),
                ExpiraUtc = DateTime.UtcNow.AddMinutes(ObtenerMinutosVencimiento()),
                EstadoPago = "draft",
                EsDemo = !DebeUsarMercadoPagoReal()
            };

            ReservaPendientePago creada = _repoReservaPendientePago.Add(solicitud);

            return new CrearReservaPendientePagoResultadoDto
            {
                SolicitudId = creada.Id,
                Fecha = creada.Fecha,
                HoraInicio = creada.HoraInicio,
                ExpiraUtc = creada.ExpiraUtc,
                PrecioTotal = creada.PrecioTotal
            };
        }

        public async Task<CrearPreferenciaResultado> CrearPreferenciaAsync(CrearPagoDto dto)
        {
            if (dto.Porcentaje is not 30 and not 100)
            {
                throw new DatoIncorrectoException("Solo se admite pagar 30% o 100%.");
            }

            ReservaPendientePago solicitud = _repoReservaPendientePago.GetById(dto.SolicitudId)
                ?? throw new NoExisteException("La solicitud de pago no existe.");

            if (!solicitud.EstaActiva(DateTime.UtcNow))
            {
                throw new DatoIncorrectoException("La solicitud de pago expiró o ya fue procesada.");
            }

            decimal monto = CalcularMonto(solicitud.PrecioTotal, dto.Porcentaje);
            string moneda = dto.CurrencyId ?? _cfg["MercadoPago:DefaultCurrency"] ?? "UYU";
            string externalReference = $"solicitud-{solicitud.Id}-{Guid.NewGuid():N}";

            solicitud.PorcentajeSeleccionado = dto.Porcentaje;
            solicitud.ExternalReference = externalReference;
            solicitud.EstadoPago = "pending";

            bool usarMercadoPagoReal = DebeUsarMercadoPagoReal();
            if (usarMercadoPagoReal)
            {
                return await CrearPreferenciaRealAsync(solicitud, monto, moneda, externalReference, dto.Porcentaje);
            }

            return await CrearPreferenciaDemoAsync(solicitud, externalReference);
        }

        public Task<Pago?> ObtenerPorPrefAsync(string preferenceId)
        {
            return _repoPago.ObtenerPorPreferenceIdAsync(preferenceId);
        }

        public async Task ProcesarWebhookAsync(string? type, long? dataId, long? idV1, string? topic)
        {
            if (!DebeUsarMercadoPagoReal())
            {
                return;
            }

            if ((type == "payment" && dataId.HasValue) || (topic == "payment" && idV1.HasValue))
            {
                long paymentId = dataId ?? idV1!.Value;
                PaymentClient paymentClient = new();
                Payment payment = await paymentClient.GetAsync(paymentId);

                string? preferenceId = null;
                string? externalReference = payment.ExternalReference;

                if (payment.Order?.Id is long merchantOrderId)
                {
                    MerchantOrderClient merchantOrderClient = new();
                    var merchantOrder = await merchantOrderClient.GetAsync(merchantOrderId);
                    preferenceId = merchantOrder.PreferenceId;
                    externalReference ??= merchantOrder.ExternalReference;
                }

                await ProcesarEstadoPagoAsync(preferenceId, externalReference, payment.Id.ToString(), payment.Status);
            }
        }

        public async Task<ConfirmarPagoRetornoResultadoDto> ConfirmarRetornoAsync(ConfirmarPagoRetornoDto dto)
        {
            if (!dto.Demo && DebeUsarMercadoPagoReal() && dto.PaymentId.HasValue)
            {
                PaymentClient paymentClient = new();
                Payment payment = await paymentClient.GetAsync(dto.PaymentId.Value);

                string? preferenceId = dto.PreferenceId;
                string? externalReference = dto.ExternalReference ?? payment.ExternalReference;

                if (payment.Order?.Id is long merchantOrderId)
                {
                    MerchantOrderClient merchantOrderClient = new();
                    var merchantOrder = await merchantOrderClient.GetAsync(merchantOrderId);
                    preferenceId ??= merchantOrder.PreferenceId;
                    externalReference ??= merchantOrder.ExternalReference;
                }

                return await ProcesarEstadoPagoAsync(preferenceId, externalReference, payment.Id.ToString(), payment.Status);
            }

            string estadoDemo = string.IsNullOrWhiteSpace(dto.Status) ? "approved" : dto.Status;
            return await ProcesarEstadoPagoAsync(dto.PreferenceId, dto.ExternalReference, dto.PaymentId?.ToString(), estadoDemo);
        }

        private async Task<CrearPreferenciaResultado> CrearPreferenciaRealAsync(
            ReservaPendientePago solicitud,
            decimal monto,
            string moneda,
            string externalReference,
            int porcentaje)
        {
            var request = new PreferenceRequest
            {
                Items = new List<PreferenceItemRequest>
                {
                    new PreferenceItemRequest
                    {
                        Title = ObtenerTituloSolicitud(solicitud, porcentaje),
                        Quantity = 1,
                        UnitPrice = monto,
                        CurrencyId = moneda
                    }
                },
                ExternalReference = externalReference,
                BackUrls = new PreferenceBackUrlsRequest
                {
                    Success = _cfg["MercadoPago:BackUrls:Success"],
                    Failure = _cfg["MercadoPago:BackUrls:Failure"],
                    Pending = _cfg["MercadoPago:BackUrls:Pending"]
                },
                AutoReturn = "approved"
            };

            string? notificationUrl = _cfg["MercadoPago:NotificationUrl"];
            if (!string.IsNullOrWhiteSpace(notificationUrl))
            {
                request.NotificationUrl = notificationUrl;
            }

            PreferenceClient client = new();
            Preference preference = await client.CreateAsync(request);

            solicitud.PreferenceId = preference.Id;
            solicitud.EsDemo = false;
            _repoReservaPendientePago.Update(solicitud);

            return new CrearPreferenciaResultado
            {
                SolicitudId = solicitud.Id,
                PreferenceId = preference.Id,
                ExternalReference = externalReference,
                Status = "pending",
                EsDemo = false,
                InitPoint = preference.InitPoint ?? preference.SandboxInitPoint,
                SandboxInitPoint = preference.SandboxInitPoint
            };
        }

        private Task<CrearPreferenciaResultado> CrearPreferenciaDemoAsync(
            ReservaPendientePago solicitud,
            string externalReference)
        {
            string preferenceId = $"demo_{Guid.NewGuid():N}";
            string baseUrl = (_cfg["Frontend:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');

            solicitud.PreferenceId = preferenceId;
            solicitud.EsDemo = true;
            _repoReservaPendientePago.Update(solicitud);

            string checkoutUrl =
                $"{baseUrl}/pago/exitoso?demo=1&status=approved&preferenceId={Uri.EscapeDataString(preferenceId)}&externalReference={Uri.EscapeDataString(externalReference)}";

            return Task.FromResult(new CrearPreferenciaResultado
            {
                SolicitudId = solicitud.Id,
                PreferenceId = preferenceId,
                ExternalReference = externalReference,
                Status = "pending",
                EsDemo = true,
                InitPoint = checkoutUrl,
                SandboxInitPoint = checkoutUrl
            });
        }

        private async Task<ConfirmarPagoRetornoResultadoDto> ProcesarEstadoPagoAsync(
            string? preferenceId,
            string? externalReference,
            string? paymentId,
            string? estadoPago)
        {
            string statusNormalizado = NormalizarEstadoPago(estadoPago);
            ReservaPendientePago solicitud = ObtenerSolicitud(preferenceId, externalReference)
                ?? throw new NoExisteException("No se encontró la solicitud asociada al pago.");

            ActualizarDatosDePago(solicitud, paymentId, statusNormalizado);

            if (solicitud.ReservaId.HasValue)
            {
                return await ConstruirResultadoReservaExistenteAsync(solicitud, statusNormalizado, paymentId);
            }

            if (!EsPagoAprobado(statusNormalizado))
            {
                return RegistrarResultadoSinConfirmacion(solicitud, statusNormalizado, paymentId);
            }

            ValidarSolicitudVigenteParaAprobacion(solicitud);

            TiposDeEstado estadoInicial = MapearEstadoReserva(statusNormalizado, solicitud);
            ReservaDto reserva = CrearReservaDesdeSolicitud(solicitud, estadoInicial);

            solicitud.ReservaId = reserva.Id;
            _repoReservaPendientePago.Update(solicitud);

            await RegistrarPagoAsync(solicitud, statusNormalizado, paymentId);
            return ConstruirResultadoAprobado(solicitud, reserva, estadoInicial, statusNormalizado, paymentId);
        }

        private async Task RegistrarPagoAsync(ReservaPendientePago solicitud, string estadoPago, string? paymentId)
        {
            if (!solicitud.ReservaId.HasValue)
            {
                return;
            }

            Pago? pagoExistente = null;
            if (!string.IsNullOrWhiteSpace(solicitud.PreferenceId))
            {
                pagoExistente = await _repoPago.ObtenerPorPreferenceIdAsync(solicitud.PreferenceId);
            }

            pagoExistente ??= !string.IsNullOrWhiteSpace(solicitud.ExternalReference)
                ? await _repoPago.ObtenerPorExternalRefAsync(solicitud.ExternalReference)
                : null;

            decimal monto = CalcularMonto(solicitud.PrecioTotal, solicitud.PorcentajeSeleccionado ?? 30);
            string moneda = _cfg["MercadoPago:DefaultCurrency"] ?? "UYU";

            if (pagoExistente == null)
            {
                await _repoPago.AgregarAsync(new Pago
                {
                    ReservaId = solicitud.ReservaId.Value,
                    PreferenceId = solicitud.PreferenceId ?? string.Empty,
                    ExternalReference = solicitud.ExternalReference,
                    PaymentId = paymentId,
                    Status = estadoPago,
                    Monto = monto,
                    Moneda = moneda
                });
                return;
            }

            pagoExistente.ReservaId = solicitud.ReservaId.Value;
            pagoExistente.PaymentId = paymentId ?? pagoExistente.PaymentId;
            pagoExistente.Status = estadoPago;
            pagoExistente.Monto = monto;
            pagoExistente.Moneda = moneda;
            pagoExistente.ActualizadoUtc = DateTime.UtcNow;
            await _repoPago.ActualizarAsync(pagoExistente);
        }

        private ConfirmarPagoRetornoResultadoDto ConstruirResultadoExistente(ReservaPendientePago solicitud, string estadoPago)
        {
            if (!solicitud.ReservaId.HasValue)
            {
                return new ConfirmarPagoRetornoResultadoDto
                {
                    ReservaId = 0,
                    Status = estadoPago,
                    NombreEstadoDePago = "Sin confirmar",
                    PaymentId = solicitud.PaymentId,
                    PreferenceId = solicitud.PreferenceId
                };
            }

            ReservaDto reserva = _servicioReserva.GetById(solicitud.ReservaId.Value)
                ?? throw new NoExisteException("La reserva asociada al pago no existe.");

            return new ConfirmarPagoRetornoResultadoDto
            {
                ReservaId = reserva.Id,
                Status = estadoPago,
                NombreEstadoDePago = reserva.NombreEstadoDePago,
                PaymentId = solicitud.PaymentId,
                PreferenceId = solicitud.PreferenceId
            };
        }

        private async Task<ConfirmarPagoRetornoResultadoDto> ConstruirResultadoReservaExistenteAsync(
            ReservaPendientePago solicitud,
            string estadoPago,
            string? paymentId)
        {
            await RegistrarPagoAsync(solicitud, estadoPago, paymentId);
            return ConstruirResultadoExistente(solicitud, estadoPago);
        }

        private ConfirmarPagoRetornoResultadoDto RegistrarResultadoSinConfirmacion(
            ReservaPendientePago solicitud,
            string estadoPago,
            string? paymentId)
        {
            _repoReservaPendientePago.Update(solicitud);
            return new ConfirmarPagoRetornoResultadoDto
            {
                ReservaId = 0,
                Status = estadoPago,
                NombreEstadoDePago = "Sin confirmar",
                PaymentId = paymentId,
                PreferenceId = solicitud.PreferenceId
            };
        }

        private void ActualizarDatosDePago(ReservaPendientePago solicitud, string? paymentId, string estadoPago)
        {
            solicitud.PaymentId = paymentId;
            solicitud.EstadoPago = estadoPago;
        }

        private void ValidarSolicitudVigenteParaAprobacion(ReservaPendientePago solicitud)
        {
            if (solicitud.EstaActiva(DateTime.UtcNow))
            {
                return;
            }

            solicitud.EstadoPago = "expired";
            _repoReservaPendientePago.Update(solicitud);
            throw new DatoIncorrectoException("La solicitud de pago expiró antes de poder confirmar la reserva.");
        }

        private ReservaDto CrearReservaDesdeSolicitud(ReservaPendientePago solicitud, TiposDeEstado estadoInicial)
        {
            return _servicioReserva.AddDesdePago(
                new CrearReservaDto
                {
                    Fecha = solicitud.Fecha,
                    ClienteId = solicitud.ClienteId,
                    NombreCliente = solicitud.NombreCliente,
                    ApellidoCliente = solicitud.ApellidoCliente,
                    EmailCliente = solicitud.EmailCliente,
                    CelularCliente = solicitud.CelularCliente,
                    ServicioId = solicitud.ServicioId,
                    HoraInicio = solicitud.HoraInicio
                },
                estadoInicial,
                solicitud.Id);
        }

        private static ConfirmarPagoRetornoResultadoDto ConstruirResultadoAprobado(
            ReservaPendientePago solicitud,
            ReservaDto reserva,
            TiposDeEstado estadoInicial,
            string estadoPago,
            string? paymentId)
        {
            return new ConfirmarPagoRetornoResultadoDto
            {
                ReservaId = reserva.Id,
                Status = estadoPago,
                NombreEstadoDePago = estadoInicial.ToString(),
                PaymentId = paymentId,
                PreferenceId = solicitud.PreferenceId
            };
        }

        private ReservaPendientePago? ObtenerSolicitud(string? preferenceId, string? externalReference)
        {
            ReservaPendientePago? solicitud = null;

            if (!string.IsNullOrWhiteSpace(preferenceId))
            {
                solicitud = _repoReservaPendientePago.ObtenerPorPreferenceId(preferenceId);
            }

            if (solicitud == null && !string.IsNullOrWhiteSpace(externalReference))
            {
                solicitud = _repoReservaPendientePago.ObtenerPorExternalReference(externalReference);
            }

            return solicitud;
        }

        private void ValidarDisponibilidad(DateTime fecha, TimeSpan horaInicio, TimeSpan horaFin)
        {
            List<BloqueHorario> bloques = ObtenerBloquesConSolicitudesAplicadas(fecha);
            List<BloqueHorario> bloquesSolicitados = bloques
                .Where(b => horaInicio < b.HoraFin && horaFin > b.HoraInicio)
                .ToList();

            if (!bloquesSolicitados.Any())
            {
                throw new ExisteException("El horario está fuera de la agenda disponible.");
            }

            bool cubreRango = bloquesSolicitados.Min(b => b.HoraInicio) <= horaInicio &&
                bloquesSolicitados.Max(b => b.HoraFin) >= horaFin;

            if (!cubreRango || bloquesSolicitados.Any(b => !b.EstaDisponible))
            {
                throw new ExisteException("El horario esta reservado");
            }
        }

        private List<BloqueHorario> ObtenerBloquesConSolicitudesAplicadas(DateTime fecha)
        {
            Agenda? agenda = _repoAgenda.BuscarPorFecha(fecha.Date);
            List<BloqueHorario> bloques = (agenda?.Bloques ?? Agenda.GenerarBloquesPorDia(fecha.Date))
                .Select(b => new BloqueHorario
                {
                    BloqueHorarioId = b.BloqueHorarioId,
                    HoraInicio = b.HoraInicio,
                    HoraFin = b.HoraFin,
                    EstaDisponible = b.EstaDisponible
                })
                .ToList();

            IEnumerable<ReservaPendientePago> solicitudes = _repoReservaPendientePago.ObtenerActivasPorFecha(fecha.Date, DateTime.UtcNow);
            foreach (ReservaPendientePago solicitud in solicitudes)
            {
                foreach (BloqueHorario bloque in bloques.Where(b => HorariosSeSolapan(b.HoraInicio, b.HoraFin, solicitud.HoraInicio, solicitud.HoraFin)))
                {
                    bloque.EstaDisponible = false;
                }
            }

            return bloques;
        }

        private void ValidarFechaReservable(DateTime fecha, TimeSpan horaInicio)
        {
            if (_repoDiaNoLaborable.Existe(fecha))
            {
                throw new ExisteException("No se puede reservar en esta fecha");
            }

            if (fecha.DayOfWeek == DayOfWeek.Sunday)
            {
                throw new DatoIncorrectoException("El domingo no se trabaja");
            }

            DateTime fechaHoraReserva = fecha.Date + horaInicio;
            if (fechaHoraReserva <= DateTime.Now)
            {
                throw new DatoIncorrectoException("La fecha y hora de la reserva deben ser posteriores al momento actual");
            }
        }

        private Cliente? ObtenerClienteSiExiste(int? clienteId)
        {
            if (!clienteId.HasValue)
            {
                return null;
            }

            Usuario usuario = _repoUsuario.GetById(clienteId.Value);
            if (usuario == null)
            {
                throw new NoExisteException("Cliente no encontrado");
            }

            if (usuario is not Cliente cliente)
            {
                throw new DatoIncorrectoException("El usuario no es un cliente");
            }

            return cliente;
        }

        private Servicio ObtenerServicioValido(int servicioId)
        {
            Servicio servicio = _repoServicio.GetById(servicioId);
            if (servicio == null)
            {
                throw new NoExisteException("Servicio no encontrado");
            }

            return servicio;
        }

        private int ObtenerMinutosVencimiento()
        {
            int minutos = _cfg.GetValue<int?>("MercadoPago:PendingHoldMinutes") ?? 20;
            return minutos < 5 ? 5 : minutos;
        }

        private static string NormalizarEstadoPago(string? estadoPago)
        {
            return string.IsNullOrWhiteSpace(estadoPago) ? "pending" : estadoPago;
        }

        private static bool EsPagoAprobado(string estadoPago)
        {
            return string.Equals(estadoPago, "approved", StringComparison.OrdinalIgnoreCase);
        }

        private bool DebeUsarMercadoPagoReal()
        {
            return _cfg.GetValue<bool>("Features:EnableRealMercadoPago")
                && !string.IsNullOrWhiteSpace(_cfg["MercadoPago:AccessToken"]);
        }

        private static decimal CalcularMonto(double precioTotal, int porcentaje)
        {
            decimal monto = Convert.ToDecimal(precioTotal) * porcentaje / 100m;
            return decimal.Round(monto, 2, MidpointRounding.AwayFromZero);
        }

        private static TiposDeEstado MapearEstadoReserva(string statusPago, ReservaPendientePago solicitud)
        {
            if (!string.Equals(statusPago, "approved", StringComparison.OrdinalIgnoreCase))
            {
                return TiposDeEstado.Pendiente;
            }

            decimal precioTotal = Convert.ToDecimal(solicitud.PrecioTotal);
            decimal monto = CalcularMonto(solicitud.PrecioTotal, solicitud.PorcentajeSeleccionado ?? 30);
            return monto >= precioTotal ? TiposDeEstado.Total : TiposDeEstado.Parcial;
        }

        private static bool HorariosSeSolapan(TimeSpan inicioA, TimeSpan finA, TimeSpan inicioB, TimeSpan finB)
        {
            return inicioA < finB && inicioB < finA;
        }

        private static string ObtenerTituloSolicitud(ReservaPendientePago solicitud, int porcentaje)
        {
            string servicio = solicitud.Servicio?.Nombre ?? "Reserva";
            return porcentaje == 100
                ? $"{servicio} - pago total"
                : $"{servicio} - seña 30%";
        }
    }
}

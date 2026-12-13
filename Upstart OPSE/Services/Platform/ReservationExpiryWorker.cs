namespace Upstart.Services.Platform
{
    /// <summary>
    /// Releases stock held by unpaid marketplace orders once their reservation window has elapsed:
    /// decreases ReservedQuantity, marks the order Expired and writes inventory transaction history.
    /// Also expires mentor-session slot holds (<see cref="IBookingService.ReleaseExpiredReservationsAsync"/>).
    /// </summary>
    public class ReservationExpiryWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReservationExpiryWorker> _logger;

        public ReservationExpiryWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<ReservationExpiryWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                // Let the API finish warming up before the first scan.
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();

                        var reservations = scope.ServiceProvider.GetRequiredService<IStockReservationService>();

                        var expired = await reservations.ExpireDueReservationsAsync(stoppingToken);

                        if (expired > 0)
                        {
                            _logger.LogInformation("Expired {Count} stock reservation(s).", expired);
                        }

                        // Mentor session holds: lapsed Pending bookings become Expired (slot freed) and their
                        // unpaid payment orders expire with them.
                        var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

                        var releasedBookings = await bookings.ReleaseExpiredReservationsAsync();

                        if (releasedBookings > 0)
                        {
                            _logger.LogInformation("Released {Count} expired mentor booking hold(s).", releasedBookings);
                        }
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Reservation expiry worker failed.");
                    }

                    await Task.Delay(Interval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Shutting down.
            }
        }
    }
}

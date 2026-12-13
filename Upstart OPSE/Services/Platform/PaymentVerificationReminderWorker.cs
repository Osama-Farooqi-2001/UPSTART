namespace Upstart.Services.Platform
{
    /// <summary>
    /// Scans unverified IBFT payments past the 24-hour acknowledgment window and emails receivers.
    /// </summary>
    public class PaymentVerificationReminderWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PaymentVerificationReminderWorker> _logger;

        public PaymentVerificationReminderWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<PaymentVerificationReminderWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                // Delay first run so the API can finish warming up.
                await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var orders = scope.ServiceProvider.GetRequiredService<IOrderService>();
                        await orders.ProcessPaymentVerificationRemindersAsync(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Payment verification reminder worker failed.");
                    }

                    await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Host shutting down during Delay — expected, not an error.
            }
        }
    }
}

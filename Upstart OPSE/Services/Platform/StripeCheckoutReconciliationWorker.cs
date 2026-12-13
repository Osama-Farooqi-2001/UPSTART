namespace Upstart.Services.Platform
{
    /// <summary>
    /// Polls Stripe for CheckoutStarted / pending card orders so Paid / Failed syncs within ~30s
    /// even when webhooks are delayed or unavailable in sandbox.
    /// </summary>
    public class StripeCheckoutReconciliationWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<StripeCheckoutReconciliationWorker> _logger;

        public StripeCheckoutReconciliationWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<StripeCheckoutReconciliationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var orders = scope.ServiceProvider.GetRequiredService<IOrderService>();
                        await orders.ReconcileStripePendingOrdersAsync(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Stripe checkout reconciliation worker failed.");
                    }

                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }
    }
}

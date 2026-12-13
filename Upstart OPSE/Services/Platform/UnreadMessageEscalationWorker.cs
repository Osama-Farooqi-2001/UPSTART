namespace Upstart.Services.Platform
{
    /// <summary>
    /// If an incoming message remains unread for over 1 hour, notify in-platform and by email.
    /// </summary>
    public class UnreadMessageEscalationWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<UnreadMessageEscalationWorker> _logger;

        public UnreadMessageEscalationWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<UnreadMessageEscalationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var messaging = scope.ServiceProvider.GetRequiredService<IMessagingService>();
                        await messaging.ProcessUnreadEscalationsAsync(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unread message escalation worker failed.");
                    }

                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Host shutting down during Delay — expected, not an error.
            }
        }
    }
}

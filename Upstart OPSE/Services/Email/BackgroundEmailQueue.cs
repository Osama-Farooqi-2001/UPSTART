using System.Threading.Channels;

namespace Upstart.Services.Email
{
    public sealed class BackgroundEmailQueue : IBackgroundEmailQueue
    {
        private readonly Channel<EmailWorkItem> _channel;
        private readonly ILogger<BackgroundEmailQueue> _logger;

        public BackgroundEmailQueue(ILogger<BackgroundEmailQueue> logger)
        {
            _logger = logger;

            _channel = Channel.CreateUnbounded<EmailWorkItem>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });
        }

        public void Enqueue(Func<IEmailService, CancellationToken, Task> work, string description)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));

            var item = new EmailWorkItem(work, string.IsNullOrWhiteSpace(description) ? "email" : description);
            if (!_channel.Writer.TryWrite(item))
            {
                _logger.LogError("Failed to enqueue background email job: {Description}", item.Description);
                return;
            }

            _logger.LogInformation("Queued background email job: {Description}", item.Description);
        }

        internal ChannelReader<EmailWorkItem> Reader => _channel.Reader;

        internal readonly record struct EmailWorkItem(Func<IEmailService, CancellationToken, Task> Work, string Description);
    }

    public sealed class BackgroundEmailWorker : BackgroundService
    {
        private readonly BackgroundEmailQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BackgroundEmailWorker> _logger;

        public BackgroundEmailWorker(BackgroundEmailQueue queue,IServiceScopeFactory scopeFactory,ILogger<BackgroundEmailWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var item in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var email = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    await item.Work(email, stoppingToken).ConfigureAwait(false);
                    _logger.LogInformation("Background email job completed: {Description}", item.Description);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Background email job failed: {Description}", item.Description);
                }
            }
        }
    }
}

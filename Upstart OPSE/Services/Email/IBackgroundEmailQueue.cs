namespace Upstart.Services.Email
{
    /// <summary>
    /// Fire-and-forget email work that outlives the HTTP request scope.
    /// Used for login alerts so sign-in never blocks on SMTP.
    /// </summary>
    public interface IBackgroundEmailQueue
    {
        void Enqueue(Func<IEmailService, CancellationToken, Task> work, string description);
    }
}

namespace PelletMonitor.Application;

public interface IBackupService
{
    Task ExportAsync(Stream destination, CancellationToken cancellationToken = default);

    Task ImportAsync(Stream source, CancellationToken cancellationToken = default);
}

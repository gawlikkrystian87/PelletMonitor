namespace PelletMonitor.Application;

public sealed class BackupFormatException : Exception
{
    public BackupFormatException(bool isUnsupportedVersion, Exception? innerException = null)
        : base("The backup file is invalid or uses an unsupported version.", innerException)
    {
        IsUnsupportedVersion = isUnsupportedVersion;
    }

    public bool IsUnsupportedVersion { get; }
}

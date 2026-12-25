using System.Reflection;
using PelletMonitor.Application;
using PelletMonitor.Domain;
using PelletMonitor.Presentation;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

public sealed class MainViewErrorHandlingTests
{
    [Fact]
    public async Task UnexpectedServiceErrorsAreLoggedAndShownToTheUser()
    {
        var failure = new IOException("The database file is unavailable.");
        var service = DispatchProxy.Create<ISeasonManagementService, FailingServiceProxy>();
        ((FailingServiceProxy)(object)service).Failure = failure;
        var originalLogger = App.UnexpectedExceptionLogger;
        Exception? loggedException = null;
        App.UnexpectedExceptionLogger = exception => loggedException = exception;

        try
        {
            var viewModel = new MainViewModel(service);
            await viewModel.InitializeAsync();

            Assert.Same(failure, loggedException);
            Assert.Contains(failure.Message, viewModel.ErrorMessage);
        }
        finally
        {
            App.UnexpectedExceptionLogger = originalLogger;
        }
    }

    public class FailingServiceProxy : DispatchProxy
    {
        public Exception Failure { get; set; } = new IOException("Unexpected service failure.");

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            return Task.FromException<IReadOnlyList<Hopper>>(Failure);
        }
    }
}

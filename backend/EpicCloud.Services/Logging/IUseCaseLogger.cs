using System.Diagnostics;
using EpicCloud.Framework.Exceptions;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Logging;

public interface IUseCaseLogger
{
    Task RunAsync(UseCaseContext context, Func<Task> useCase);

    Task<T> RunAsync<T>(UseCaseContext context, Func<Task<T>> useCase);
}

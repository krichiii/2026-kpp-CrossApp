using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace Api.Handlers;

public sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            DomainException ex => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = ex.Message,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10"
            },
            ArgumentException ex => new HttpValidationProblemDetails(new Dictionary<string, string[]>
            {
                [ToCamelCase(ex.ParamName ?? "request")] = [StripParamSuffix(ex)]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            },
            // Тіло не читається (зламаний JSON, невірний тип поля). У Development мінімальні API
            // кидають цей виняток замість відповіді 400, тож без цієї гілки він став би 500.
            BadHttpRequestException ex => new ProblemDetails
            {
                Status = ex.StatusCode,
                Title = ReasonPhrases.GetReasonPhrase(ex.StatusCode),
                Detail = "Не вдалося прочитати запит: перевірте, що тіло — коректний JSON потрібної форми."
            },
            _ => null
        };

        if (problem is null)
        {
            return false;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;

        if (await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        }))
        {
            return true;
        }

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    // ArgumentException.Message дописує " (Parameter 'x')" — у відповідь віддаємо лише людський текст.
    private static string StripParamSuffix(ArgumentException ex)
    {
        var message = ex.Message.Split('\n')[0].TrimEnd(); // ArgumentOutOfRange додає "Actual value was ..."
        var cut = message.IndexOf(" (Parameter '", StringComparison.Ordinal);
        return cut >= 0 ? message[..cut] : message;
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}

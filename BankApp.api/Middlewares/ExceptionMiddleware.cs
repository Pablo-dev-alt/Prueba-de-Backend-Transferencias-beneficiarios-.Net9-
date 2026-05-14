using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankApp.api.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext httpContext)
        {
            try
            {
                await _next(httpContext);
            }
            catch (Exception ex)
            {
                // Log exception
                Serilog.Log.Error(ex, "Unhandled exception for request {Path}", httpContext.Request.Path);
                await HandleExceptionAsync(httpContext, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var traceId = context.TraceIdentifier;
            var pd = new ProblemDetails
            {
                Title = "An error occurred",
                Detail = exception.Message,
                Instance = context.Request.Path
            };

            int status = StatusCodes.Status500InternalServerError;

            switch (exception)
            {
                case ArgumentException argEx:
                    status = StatusCodes.Status400BadRequest;
                    pd.Title = "Validation error";
                    pd.Type = "https://errors.demo.bank/validation";
                    pd.Extensions["errors"] = new { message = new[] { argEx.Message } };
                    break;
                case KeyNotFoundException _:
                    status = StatusCodes.Status404NotFound;
                    pd.Title = "Resource not found";
                    pd.Type = "https://errors.demo.bank/not-found";
                    break;
                case InvalidOperationException invalOp:
                    status = StatusCodes.Status400BadRequest;
                    pd.Title = "Business rule violation";
                    pd.Type = "https://errors.demo.bank/business";
                    pd.Extensions["errors"] = new { message = new[] { invalOp.Message } };
                    break;
                default:
                    // detect duplicate key text (MySQL) for idempotency/conflict
                    if (exception.Message != null && exception.Message.Contains("Duplicate entry", StringComparison.OrdinalIgnoreCase))
                    {
                        status = StatusCodes.Status409Conflict;
                        pd.Title = "Conflict";
                        pd.Type = "https://errors.demo.bank/conflict";
                    }
                    else
                    {
                        status = StatusCodes.Status500InternalServerError;
                        pd.Title = "Unexpected error";
                        pd.Type = "https://errors.demo.bank/internal";
                    }
                    break;
            }

            pd.Status = status;
            pd.Extensions["traceId"] = traceId;

            var result = JsonSerializer.Serialize(pd, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = status;
            return context.Response.WriteAsync(result);
        }
    }
}

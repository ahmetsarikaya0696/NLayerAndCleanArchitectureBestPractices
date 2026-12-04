using App.Services;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace App.API.Extensions;

/// <summary>Maps service outcomes to the existing HTTP response envelope.</summary>
public static class ServiceResultExtensions
{
    public static IActionResult ToActionResult<T>(this ServiceResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result switch
        {
            ServiceResult<T>.Succeeded { Code: HttpStatusCode.NoContent } =>
                new NoContentResult(),

            ServiceResult<T>.Succeeded { Code: HttpStatusCode.Created } created =>
                new CreatedResult(created.CreatedUrl, CreateResponse(result)),

            ServiceResult<T>.Succeeded or ServiceResult<T>.Failed =>
                new ObjectResult(CreateResponse(result))
                {
                    StatusCode = (int)result.StatusCode
                },

            _ => new StatusCodeResult(500)
        };
    }

    public static IActionResult ToActionResult(this ServiceResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result switch
        {
            ServiceResult.Succeeded { Code: HttpStatusCode.NoContent } =>
                new NoContentResult(),

            ServiceResult.Succeeded or ServiceResult.Failed =>
                new ObjectResult(CreateResponse(result))
                {
                    StatusCode = (int)result.StatusCode
                },

            _ => new StatusCodeResult(500)
        };
    }

    private static object CreateResponse<T>(ServiceResult<T> result) => new
    {
        result.Data,
        result.ErrorMessages,
        result.Message,
        result.IsSuccess,
        result.Warnings
    };

    private static object CreateResponse(ServiceResult result) => new
    {
        result.ErrorMessages,
        result.Message,
        result.IsSuccess,
        result.Warnings
    };
}

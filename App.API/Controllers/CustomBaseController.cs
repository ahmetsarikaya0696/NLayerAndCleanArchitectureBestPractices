using App.API.Extensions;
using App.Services;
using Microsoft.AspNetCore.Mvc;

namespace App.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CustomBaseController : ControllerBase
{
    [NonAction]
    public IActionResult CreateActionResult<T>(ServiceResult<T> result)
        => result.ToActionResult();

    [NonAction]
    public IActionResult CreateActionResult(ServiceResult result)
        => result.ToActionResult();
}

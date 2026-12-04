using API.Extensions;
using Application;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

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

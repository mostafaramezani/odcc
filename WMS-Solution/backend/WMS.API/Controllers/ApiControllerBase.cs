using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Application.Common;

namespace WMS.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(Result<T> result) =>
        result.Succeeded ? Ok(result.Data) : BadRequest(new { error = result.Error });

    protected IActionResult FromResult(Result result) =>
        result.Succeeded ? Ok() : BadRequest(new { error = result.Error });
}

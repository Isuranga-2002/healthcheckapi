using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthCheckApi.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]

public class TestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "The test endpoint is working successfully!"
        });
    }
}
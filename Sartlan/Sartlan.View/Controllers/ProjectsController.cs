using Microsoft.AspNetCore.Mvc;

namespace Sartlan.View.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProjectsController : ControllerBase
{
    public ProjectsController()
    {
    }
    
    [HttpGet]
    [Route("list")]
    public async Task<ActionResult> Authenticate()
    {
        return Ok("Говно!");
    }
}
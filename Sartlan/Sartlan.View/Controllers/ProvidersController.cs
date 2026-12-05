using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.Modules.Providers.Commands;
using Sartlan.Application.Modules.Providers.Commands.Handlers;
using Sartlan.Application.Modules.Providers.Queries;
using Sartlan.Application.Modules.Providers.Queries.Handlers;
using Sartlan.Application.OperationResults.Enums;
using Sartlan.Domain.Enums;

namespace Sartlan.View.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProvidersController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;

    public ProvidersController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProviderDto>>> GetProviders()
    {
        var handler = handlerFactory.GetHandler<IGetProvidersHandler>();

        var response = await handler.Handle(new GetProvidersQuery(), HttpContext.RequestAborted);

        return Ok(response.Value);
    }

    // Provider settings are stored per provider kind, so the kind comes from the route.
    [HttpPut("{type}")]
    public async Task<ActionResult<ProviderDto>> UpdateProvider(LlmProviderType type, UpdateProviderCommand request)
    {
        request.Type = type;

        var handler = handlerFactory.GetHandler<IUpdateProviderHandler>();

        var response = await handler.Handle(request, HttpContext.RequestAborted);

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }

    [HttpPut("{type}/current")]
    public async Task<ActionResult<ProviderDto>> SetCurrentProvider(LlmProviderType type)
    {
        var handler = handlerFactory.GetHandler<ISetCurrentProviderHandler>();

        var response = await handler.Handle(new SetCurrentProviderCommand { Type = type }, HttpContext.RequestAborted);

        if (!response.IsSuccess)
        {
            return NotFound(response.Error);
        }

        return Ok(response.Value);
    }

    // apiUrl asks about an address typed into the settings dialog but not saved yet.
    [HttpGet("{type}/models")]
    public async Task<ActionResult<List<string>>> GetProviderModels(LlmProviderType type, [FromQuery] string? apiUrl)
    {
        var handler = handlerFactory.GetHandler<IGetProviderModelsHandler>();

        var response = await handler.Handle(
            new GetProviderModelsQuery { Type = type, ApiUrl = apiUrl },
            HttpContext.RequestAborted);

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }
}

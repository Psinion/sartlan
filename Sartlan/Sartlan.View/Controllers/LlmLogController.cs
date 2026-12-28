using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Llm;
using Sartlan.Application.Modules.LlmLog.Commands;
using Sartlan.Application.Modules.LlmLog.Commands.Handlers;
using Sartlan.Application.Modules.LlmLog.Queries;
using Sartlan.Application.Modules.LlmLog.Queries.Handlers;
using Sartlan.Application.OperationResults.Base;

namespace Sartlan.View.Controllers;

// The model server stops being a black box: every completion the process sent, with its answer,
// its reason and its cost in time. The journal lives in memory and dies with the restart.
[ApiController]
[Route("api/[controller]")]
public class LlmLogController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;

    public LlmLogController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LlmCallEntryDto>>> GetLlmLog(
        [FromQuery] int limit = 100,
        [FromQuery] long? projectId = null)
    {
        var handler = handlerFactory.GetHandler<IGetLlmLogHandler>();

        var response = await handler.Handle(new GetLlmLogQuery { Limit = limit, ProjectId = projectId });

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }

    [HttpDelete]
    public async Task<ActionResult<int>> ClearLlmLog()
    {
        var handler = handlerFactory.GetHandler<IClearLlmLogHandler>();

        var response = await handler.Handle(new ClearLlmLogCommand());

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }
}

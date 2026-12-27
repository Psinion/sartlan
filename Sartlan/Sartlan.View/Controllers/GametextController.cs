using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults.Enums;

namespace Sartlan.View.Controllers;

// Entry-level endpoints of a Game Text Project: one line edited by hand, one line translated on
// its own — a single-entry batch, the same command the Run drives over many.
[Route("api/[controller]")]
[ApiController]
public class GametextController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;

    public GametextController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }

    [HttpPost("entries/{entryId}/translate")]
    public async Task<ActionResult<List<TextEntryDto>>> TranslateEntry(long entryId)
    {
        var handler = handlerFactory.GetHandler<ITranslateTextEntryBatchHandler>();

        var response = await handler.Handle(
            new TranslateTextEntryBatchCommand { EntryIds = [entryId] },
            HttpContext.RequestAborted);

        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }

    [HttpPut("entries/{entryId}")]
    public async Task<ActionResult<TextEntryDto>> UpdateEntry(long entryId, UpdateTextEntryCommand request)
    {
        var handler = handlerFactory.GetHandler<IUpdateTextEntryHandler>();

        var response = await handler.Handle(request with { EntryId = entryId }, HttpContext.RequestAborted);

        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }
}

using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Modules.Translationese.Commands;
using Sartlan.Application.Modules.Translationese.Commands.Handlers;
using Sartlan.Application.Modules.Translationese.Queries;
using Sartlan.Application.Modules.Translationese.Queries.Handlers;

namespace Sartlan.View.Controllers;

// The Translationese Watchlist: app-wide, editable, and reporting how often each construction fires
// — the page where a person keeps the list of канцелярит short and current.
[Route("api/[controller]")]
[ApiController]
public class TranslationeseController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;

    public TranslationeseController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }

    [HttpGet]
    public async Task<ActionResult<List<TranslationeseEntryDto>>> GetEntries()
    {
        var handler = handlerFactory.GetHandler<IGetTranslationeseEntriesHandler>();

        var response = await handler.Handle(new GetTranslationeseEntriesQuery(), HttpContext.RequestAborted);

        return Ok(response.Value);
    }

    // Candidates mined from hand-finished Model drafts; never stored, never applied by themselves.
    [HttpGet("candidates")]
    public async Task<ActionResult<List<TranslationeseCandidateDto>>> GetCandidates()
    {
        var handler = handlerFactory.GetHandler<IGetTranslationeseCandidatesHandler>();

        var response = await handler.Handle(new GetTranslationeseCandidatesQuery(), HttpContext.RequestAborted);

        return Ok(response.Value);
    }

    [HttpPost]
    public async Task<ActionResult<TranslationeseEntryDto>> Create(CreateTranslationeseEntryCommand request)
    {
        var handler = handlerFactory.GetHandler<ICreateTranslationeseEntryHandler>();

        var response = await handler.Handle(request, HttpContext.RequestAborted);

        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<TranslationeseEntryDto>> Update(long id, UpdateTranslationeseEntryCommand request)
    {
        request.Id = id;

        var handler = handlerFactory.GetHandler<IUpdateTranslationeseEntryHandler>();

        var response = await handler.Handle(request, HttpContext.RequestAborted);

        if (!response.IsSuccess)
        {
            return response.Error.Code == "not_found" ? NotFound(response.Error) : BadRequest(response.Error);
        }

        return Ok(response.Value);
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(long id)
    {
        var handler = handlerFactory.GetHandler<IDeleteTranslationeseEntryHandler>();

        var response = await handler.Handle(new DeleteTranslationeseEntryCommand { Id = id }, HttpContext.RequestAborted);

        if (!response.IsSuccess)
        {
            return NotFound(response.Error);
        }

        return NoContent();
    }
}

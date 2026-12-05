using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults.Enums;
using Sartlan.Data.EF.Access.Handlers.Projects.Commands;

namespace Sartlan.View.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ChainLinksController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;
    
    public ChainLinksController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }
    
    [HttpGet("by_project/{projectId}")]
    public async Task<ActionResult<List<ChainLinkDto>>> GetChainedLinkByProject(int projectId)
    {
        var handler = handlerFactory.GetHandler<IGetChainedLinksByProjectHandler>();
        
        var response = await handler.Handle(new GetChainedLinksByProjectQuery(projectId));
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }
    
    [HttpPost("divide_text/{projectId}")]
    public async Task<ActionResult<List<ChainLinkDto>>> DivideTextToChainLinksByProject(
        long projectId, 
        DivideTextToChainLinksCommand request
        )
    {
        request.ProjectId = projectId;
        
        var handler = handlerFactory.GetHandler<IDivideTextToChainLinksHandler>();
        
        var response = await handler.Handle(request);
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }
    
    [HttpPost]
    public async Task<ActionResult<ChainLinkDto>> CreateChainLink(CreateChainLinkCommand request)
    {
        var handler = handlerFactory.GetHandler<ICreateChainLinkHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
    
    // Translating one link: the model server is called by the backend, which also writes
    // the translation, its status and how long generation took.
    [HttpPost("{chainLinkId}/translate")]
    public async Task<ActionResult<ChainLinkDto>> TranslateChainLink(long chainLinkId)
    {
        var handler = handlerFactory.GetHandler<ITranslateChainLinkHandler>();
        
        var response = await handler.Handle(
            new TranslateChainLinkCommand { ChainLinkId = chainLinkId },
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
    
    // A person selected a stretch of a Translation and asks for another version of it. Nothing is
    // stored: the answer is a Variant, and applying it is an ordinary hand edit.
    [HttpPost("{chainLinkId}/rewrite")]
    public async Task<ActionResult<RewriteResultDto>> RewriteChainLink(long chainLinkId, RewriteChainLinkCommand request)
    {
        request.ChainLinkId = chainLinkId;

        var handler = handlerFactory.GetHandler<IRewriteChainLinkHandler>();

        var response = await handler.Handle(request, HttpContext.RequestAborted);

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

    // A person has read the Verdict and accepts the Translation: the link leaves Review, its text and
    // its findings untouched. Deleting the dismissal sends the link back into Review.
    [HttpPost("{chainLinkId}/dismiss")]
    public Task<ActionResult<ChainLinkDto>> DismissVerdict(long chainLinkId)
        => ReviewVerdict(chainLinkId, true);

    [HttpDelete("{chainLinkId}/dismiss")]
    public Task<ActionResult<ChainLinkDto>> RestoreVerdict(long chainLinkId)
        => ReviewVerdict(chainLinkId, false);

    private async Task<ActionResult<ChainLinkDto>> ReviewVerdict(long chainLinkId, bool dismissed)
    {
        var handler = handlerFactory.GetHandler<IDismissVerdictHandler>();

        var response = await handler.Handle(new DismissVerdictCommand
        {
            ChainLinkId = chainLinkId,
            Dismissed = dismissed
        });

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

    [HttpPut("{chainLinkId}")]
    public async Task<ActionResult<ChainLinkDto>> UpdateChainLink(long chainLinkId, UpdateChainLinkCommand request)
    {
        request.Id = chainLinkId;
        
        var handler = handlerFactory.GetHandler<IUpdateChainLinkHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
}
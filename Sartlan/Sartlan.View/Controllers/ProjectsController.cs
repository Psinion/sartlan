using System.Text;
using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults.Enums;
using Sartlan.Domain.Enums;
using Sartlan.View.Workers;

namespace Sartlan.View.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProjectsController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;
    private readonly TranslationRunWorker translationRunWorker;
    
    public ProjectsController(IHandlerFactory handlerFactory, TranslationRunWorker translationRunWorker)
    {
        this.handlerFactory = handlerFactory;
        this.translationRunWorker = translationRunWorker;
    }
    
    [HttpGet]
    [Route("list")]
    public async Task<ActionResult<ProjectCompactDto>> GetCompactProjectsList()
    {
        var handler = handlerFactory.GetHandler<IGetCompactProjectsHandler>();
        
        var response = await handler.Handle(new GetCompactProjectsQuery());
        
        return Ok(response.Value);
    }
    
    [HttpGet("{projectId}")]
    public async Task<ActionResult<ProjectCompactDto>> GetProject(int projectId)
    {
        var handler = handlerFactory.GetHandler<IGetProjectHandler>();
        
        var response = await handler.Handle(new GetProjectQuery(projectId));
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }
    
    [HttpPost]
    public async Task<ActionResult<ProjectCompactDto>> CreateProject(CreateProjectCommand request)
    {
        var handler = handlerFactory.GetHandler<ICreateProjectHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
    
    [HttpPut("{projectId}")]
    public async Task<ActionResult<ProjectCompactDto>> UpdateProject(long projectId, UpdateProjectCommand request)
    {
        request.Id = projectId;
        
        var handler = handlerFactory.GetHandler<IUpdateProjectHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
    
    // Terms this Project's Chain keeps repeating, offered as a Glossary nobody wrote. They are stored
    // unapproved: nothing about them binds the model or the checks until a person confirms them here.
    [HttpPost("{projectId}/glossary/propose")]
    public async Task<ActionResult<ProjectCompactDto>> ProposeGlossaryEntries(long projectId)
    {
        var handler = handlerFactory.GetHandler<IProposeGlossaryEntriesHandler>();
        
        var response = await handler.Handle(
            new ProposeGlossaryEntriesCommand { ProjectId = projectId },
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
    
    // How far the running Glossary Map pass has got, so the settings UI can show «X из Y» while the
    // pass itself is still going in another request. Read from memory, not the database.
    [HttpGet("{projectId}/glossary/progress")]
    public async Task<ActionResult<GlossaryScanProgressDto>> GetGlossaryScanProgress(long projectId)
    {
        var handler = handlerFactory.GetHandler<IGetGlossaryScanProgressHandler>();
        
        var response = await handler.Handle(new GetGlossaryScanProgressQuery(projectId));
        
        return Ok(response.Value);
    }

    // The card about the story — plot, characters, how explicit the book is and whether it ends.
    // A person reads it to decide whether the book is worth translating at all; it follows their own
    // instruction when one is set. Cancelling the request stops the Map, the notes already read still
    // compose the card.
    [HttpPost("{projectId}/synopsis")]
    public async Task<ActionResult<ProjectDto>> ComposeSynopsis(long projectId)
    {
        var handler = handlerFactory.GetHandler<IComposeSynopsisHandler>();

        var response = await handler.Handle(
            new ComposeSynopsisCommand { ProjectId = projectId },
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

    [HttpGet("{projectId}/synopsis/progress")]
    public async Task<ActionResult<SynopsisProgressDto>> GetSynopsisProgress(long projectId)
    {
        var handler = handlerFactory.GetHandler<IGetSynopsisProgressHandler>();

        var response = await handler.Handle(new GetSynopsisProgressQuery(projectId));

        return Ok(response.Value);
    }
    
    // «Перевести всё» is not a browser loop: the server drives the Chain itself, so closing the tab
    // stops nothing. A Project has one Run going at most. A Re-check Run (ADR 0019) starts the same
    // way with kind=1 and reads finished Translations against the Reference Text.
    [HttpPost("{projectId}/run")]
    public async Task<ActionResult<TranslationRunDto>> StartTranslationRun(
        long projectId, [FromQuery] TranslationRunKind kind = TranslationRunKind.Translate)
    {
        var handler = handlerFactory.GetHandler<IStartTranslationRunHandler>();
        
        var response = await handler.Handle(new StartTranslationRunCommand { ProjectId = projectId, Kind = kind });
        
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
    
    // Stopping is the stored decision first, then the interruption of the request in flight — the
    // link being translated rolls back to Pending the way any interrupted translation does.
    [HttpPost("{projectId}/run/stop")]
    public async Task<ActionResult<TranslationRunDto>> StopTranslationRun(long projectId)
    {
        var handler = handlerFactory.GetHandler<IStopTranslationRunHandler>();
        
        var response = await handler.Handle(new StopTranslationRunCommand { ProjectId = projectId });
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }
        
        translationRunWorker.Cancel(projectId);
        
        return Ok(response.Value);
    }
    
    // What the Run of this Project is doing right now — the newest one, Running or not. A page that
    // opens mid-Run finds the live Run here and starts watching.
    [HttpGet("{projectId}/run")]
    public async Task<ActionResult<TranslationRunDto>> GetCurrentTranslationRun(long projectId)
    {
        var handler = handlerFactory.GetHandler<IGetCurrentTranslationRunHandler>();
        
        var response = await handler.Handle(new GetCurrentTranslationRunQuery(projectId));
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }

    // A game file arriving as it is on disk: the extraction script POSTs the file it wrote, and the
    // format adapter reads the shape. The body is the raw file, not a JSON-wrapped copy of it.
    [HttpPost("{projectId}/gametext/import")]
    [DisableRequestSizeLimit]
    public async Task<ActionResult<GametextImportResultDto>> ImportGametext(
        long projectId, [FromQuery] string format = "faraway")
    {
        using var reader = new StreamReader(Request.Body);
        var fileJson = await reader.ReadToEndAsync();
        
        var handler = handlerFactory.GetHandler<IGametextImportHandler>();
        
        var response = await handler.Handle(
            new GametextImportCommand { ProjectId = projectId, Format = format, FileJson = fileJson },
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
    
    // One page of the Game Text table in reading order.
    [HttpGet("{projectId}/gametext")]
    public async Task<ActionResult<TextEntryPageDto>> GetGametextEntries(
        long projectId, [FromQuery] int skip = 0, [FromQuery] int take = 500)
    {
        var handler = handlerFactory.GetHandler<IGetGametextEntriesHandler>();
        
        var response = await handler.Handle(
            new GetGametextEntriesQuery { ProjectId = projectId, Skip = skip, Take = take });
        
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
    
    // The whole table counted: the progress line must not trust the loaded page while a Run
    // translates hundreds of lines behind it.
    [HttpGet("{projectId}/gametext/summary")]
    public async Task<ActionResult<GametextSummaryDto>> GetGametextSummary(long projectId)
    {
        var handler = handlerFactory.GetHandler<IGetGametextSummaryHandler>();

        var response = await handler.Handle(new GetGametextSummaryQuery { ProjectId = projectId });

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

    // The whole table written back in the game's own file order. The candidate count — lines whose
    // Translation is missing or equal to the Source Text — travels in a header so a script can
    // check it without parsing the file back.
    [HttpGet("{projectId}/gametext/export")]
    public async Task<IActionResult> ExportGametext(long projectId, [FromQuery] string format = "faraway")
    {
        var handler = handlerFactory.GetHandler<IGametextExportHandler>();
        
        var response = await handler.Handle(new GametextExportQuery { ProjectId = projectId, Format = format });
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }
        
        var json = GametextFormats.Write(format, response.Value!.Entries);
        
        Response.Headers["X-Gametext-Candidates"] = response.Value.Candidates.Count.ToString();
        
        return File(Encoding.UTF8.GetBytes(json), "application/json", $"gametext_{projectId}.json");
    }
}
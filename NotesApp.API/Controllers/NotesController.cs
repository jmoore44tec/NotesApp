using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotesApp.API.Data;
using NotesApp.API.Models.DataTransferObjects;
using NotesApp.API.Models.DomainModels;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace NotesApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotesController : ControllerBase
    {
        private readonly NotesDbContext dbContext;
        private readonly ILogger<NotesController> logger;

        public NotesController(NotesDbContext dbContext, ILogger<NotesController> logger)
        {
            this.dbContext = dbContext;
            this.logger = logger;
        }


        [HttpPost]
        public async Task<IActionResult> AddNote([FromBody] AddNoteRequest addNoteRequest)
        {
            try
            {
                // validate input model
                if (!ModelState.IsValid)
                {
                    logger.LogWarning("invalid model state for add note request");
                    return BadRequest(ModelState);
                }

                // additional manual validation
                if (string.IsNullOrWhiteSpace(addNoteRequest.Title))
                {
                    return BadRequest("title is required");
                }

                if (addNoteRequest.Title.Length > 200)
                {
                    return BadRequest("title cannot exceed 200 characters");
                }

                if (!string.IsNullOrEmpty(addNoteRequest.Description) && addNoteRequest.Description.Length > 10000)
                {
                    return BadRequest("description cannot exceed 10000 characters");
                }

                // convert the dto to domain model
                var note = new Models.DomainModels.Note
                {
                    Title = addNoteRequest.Title.Trim(),
                    Description = addNoteRequest.Description?.Trim(),
                    ColorHex = ValidateColorHex(addNoteRequest.ColorHex),
                    DateCreated = DateTime.UtcNow
                };

                await dbContext.Notes.AddAsync(note);
                await dbContext.SaveChangesAsync();

                logger.LogInformation("note created with id: {NoteId}", note.Id);

                // return dto instead of domain model
                var responseDto = new Models.DataTransferObjects.Notes
                {
                    Id = note.Id,
                    Title = note.Title,
                    Description = note.Description,
                    ColorHex = note.ColorHex,
                    DateCreated = note.DateCreated
                };

                return CreatedAtAction(nameof(GetNoteById), new { id = note.Id }, responseDto);
            }
            catch (DbUpdateException dbEx)
            {
                logger.LogError(dbEx, "database error while creating note");
                return StatusCode(500, "unable to save note due to database error");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "unexpected error while creating note");
                return StatusCode(500, "an unexpected error occurred");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllNotes()
        {
            try
            {
                var notes = await dbContext.Notes
                    .ToListAsync();

                var notesDataTransferObjects = new List<Models.DataTransferObjects.Notes>();
                foreach (var note in notes)
                {
                    notesDataTransferObjects.Add(new Models.DataTransferObjects.Notes
                    {
                        Id = note.Id,
                        Title = note.Title,
                        Description = note.Description,
                        ColorHex = note.ColorHex,
                        DateCreated = note.DateCreated
                    });
                }

                return Ok(notesDataTransferObjects);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "error retrieving all notes");
                return StatusCode(500, "unable to retrieve notes");
            }
        }

        [HttpGet]
        [Route("{id:Guid}")]
        public async Task<IActionResult> GetNoteById(Guid id)
        {
            try
            {
                var noteDomainObject = await dbContext.Notes.FindAsync(id);

                if (noteDomainObject != null)
                {
                    var noteDataTransferObjects = new Models.DataTransferObjects.Notes
                    {
                        Id = noteDomainObject.Id,
                        Title = noteDomainObject.Title,
                        Description = noteDomainObject.Description,
                        ColorHex = noteDomainObject.ColorHex,
                        DateCreated = noteDomainObject.DateCreated
                    };
                    return Ok(noteDataTransferObjects);
                }
                else
                {
                    logger.LogWarning("note not found with id: {NoteId}", id);
                    return NotFound($"note with id {id} not found");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "error retrieving note with id: {NoteId}", id);
                return StatusCode(500, "unable to retrieve note");
            }
        }

        [HttpPut]
        [Route("{id:Guid}")]
        public async Task<IActionResult> UpdateNote(Guid id, [FromBody] UpdateNoteRequest updateNoteRequest)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // additional validation
                if (string.IsNullOrWhiteSpace(updateNoteRequest.Title))
                {
                    return BadRequest("title is required");
                }

                if (updateNoteRequest.Title.Length > 200)
                {
                    return BadRequest("title cannot exceed 200 characters");
                }

                if (!string.IsNullOrEmpty(updateNoteRequest.Description) && updateNoteRequest.Description.Length > 10000)
                {
                    return BadRequest("description cannot exceed 10000 characters");
                }

                var existingNote = await dbContext.Notes.FindAsync(id);

                if (existingNote != null)
                {
                    existingNote.Title = updateNoteRequest.Title.Trim();
                    existingNote.Description = updateNoteRequest.Description?.Trim();
                    existingNote.ColorHex = ValidateColorHex(updateNoteRequest.ColorHex);

                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("note updated with id: {NoteId}", id);

                    // return updated note as dto
                    var updatedNoteDto = new Models.DataTransferObjects.Notes
                    {
                        Id = existingNote.Id,
                        Title = existingNote.Title,
                        Description = existingNote.Description,
                        ColorHex = existingNote.ColorHex,
                        DateCreated = existingNote.DateCreated
                    };

                    return Ok(updatedNoteDto);
                }
                else
                {
                    logger.LogWarning("note not found for update with id: {NoteId}", id);
                    return NotFound($"note with id {id} not found");
                }
            }
            catch (DbUpdateException dbEx)
            {
                logger.LogError(dbEx, "database error while updating note with id: {NoteId}", id);
                return StatusCode(500, "unable to update note due to database error");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "unexpected error while updating note with id: {NoteId}", id);
                return StatusCode(500, "an unexpected error occurred");
            }
        }

        [HttpDelete]
        [Route("{id:Guid}")]
        public async Task<IActionResult> DeleteNote(Guid id)
        {
            try
            {
                var existingNote = await dbContext.Notes.FindAsync(id);

                if (existingNote != null)
                {
                    dbContext.Notes.Remove(existingNote);
                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("note deleted with id: {NoteId}", id);
                    return NoContent(); // 204 no content is standard for successful delete
                }
                else
                {
                    logger.LogWarning("note not found for deletion with id: {NoteId}", id);
                    return NotFound($"note with id {id} not found");
                }
            }
            catch (DbUpdateException dbEx)
            {
                logger.LogError(dbEx, "database error while deleting note with id: {NoteId}", id);
                return StatusCode(500, "unable to delete note due to database error");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "unexpected error while deleting note with id: {NoteId}", id);
                return StatusCode(500, "an unexpected error occurred");
            }
        }

        // helper method to validate color hex format
        private string ValidateColorHex(string colorHex)
        {
            if (string.IsNullOrEmpty(colorHex))
            {
                return "#ffffff"; // default color
            }

            // basic hex color validation
            if (System.Text.RegularExpressions.Regex.IsMatch(colorHex, "^#([A-Fa-f0-9]{6}|[A-Fa-f0-9]{3})$"))
            {
                return colorHex;
            }

            return "#ffffff"; // fallback to default if invalid
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ICEComputer.API.Data;
using ICEComputer.API.DTOs;
using ICEComputer.API.Identity;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GovernmentUpdatesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public GovernmentUpdatesController(
        ApplicationDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private bool IsAdminOrSuperAdmin() =>
        User.IsInRole(RoleConstants.SuperAdmin) ||
        User.IsInRole(RoleConstants.AdminStaff);

    private static GovernmentUpdateResponseDto MapToDto(GovernmentUpdate item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Category = item.Category,
        Description = item.Description,
        Eligibility = item.Eligibility,
        RequiredDocuments = item.RequiredDocuments,
        ApplicationStartDate = item.ApplicationStartDate,
        ApplicationLastDate = item.ApplicationLastDate,
        OfficialLink = item.OfficialLink,
        AttachmentUrl = item.AttachmentUrl,
        AttachmentType = item.AttachmentType,
        IsImportant = item.IsImportant,
        IsPublished = item.IsPublished,
        PublishedAt = item.PublishedAt,
        CreatedAt = item.CreatedAt,
        UpdatedAt = item.UpdatedAt,
        CreatedBy = item.CreatedBy
    };

    private void DeleteAttachmentFileIfExists(string? attachmentUrl)
    {
        if (string.IsNullOrWhiteSpace(attachmentUrl)) return;

        var webRoot = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

        var relativePath = attachmentUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(webRoot, relativePath);

        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    // GET: api/GovernmentUpdates
    // Admin/SuperAdmin see all updates; Students/Faculty see published updates only, latest first
    [HttpGet]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Faculty},{RoleConstants.Student}")]
    public async Task<ActionResult<IEnumerable<GovernmentUpdateResponseDto>>> GetUpdates(
        [FromQuery] string? search = null,
        [FromQuery] string? category = null,
        [FromQuery] bool? onlyImportant = null)
    {
        var query = _context.GovernmentUpdates.AsNoTracking().AsQueryable();

        if (!IsAdminOrSuperAdmin())
        {
            query = query.Where(u => u.IsPublished);
        }

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var catLower = category.Trim().ToLower();
            query = query.Where(u => u.Category.ToLower() == catLower);
        }

        if (onlyImportant == true)
        {
            query = query.Where(u => u.IsImportant);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.Title.ToLower().Contains(term) ||
                u.Description.ToLower().Contains(term) ||
                u.Eligibility.ToLower().Contains(term) ||
                u.Category.ToLower().Contains(term));
        }

        var updates = await query
            .OrderByDescending(u => u.PublishedAt ?? u.CreatedAt)
            .Select(u => MapToDto(u))
            .ToListAsync();

        return Ok(updates);
    }

    // GET: api/GovernmentUpdates/{id}
    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Faculty},{RoleConstants.Student}")]
    public async Task<ActionResult<GovernmentUpdateResponseDto>> GetUpdateById(int id)
    {
        var item = await _context.GovernmentUpdates
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (item == null)
        {
            return NotFound(new { message = $"Government update with ID {id} not found." });
        }

        if (!IsAdminOrSuperAdmin() && !item.IsPublished)
        {
            return NotFound(new { message = $"Government update with ID {id} is not published." });
        }

        return Ok(MapToDto(item));
    }

    // POST: api/GovernmentUpdates
    // Only SuperAdmin and AdminStaff can create updates
    [HttpPost]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<ActionResult<GovernmentUpdateResponseDto>> CreateUpdate([FromBody] CreateGovernmentUpdateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userName = User.FindFirstValue(ClaimTypes.Name)
            ?? User.FindFirstValue(ClaimTypes.MobilePhone)
            ?? "Admin";

        var now = DateTime.UtcNow;

        var entity = new GovernmentUpdate
        {
            Title = dto.Title.Trim(),
            Category = dto.Category.Trim(),
            Description = dto.Description.Trim(),
            Eligibility = dto.Eligibility?.Trim() ?? string.Empty,
            RequiredDocuments = dto.RequiredDocuments?.Trim() ?? string.Empty,
            ApplicationStartDate = dto.ApplicationStartDate,
            ApplicationLastDate = dto.ApplicationLastDate,
            OfficialLink = dto.OfficialLink?.Trim() ?? string.Empty,
            IsImportant = dto.IsImportant,
            IsPublished = dto.IsPublished,
            PublishedAt = dto.IsPublished ? now : null,
            CreatedAt = now,
            UpdatedAt = null,
            CreatedBy = userName
        };

        _context.GovernmentUpdates.Add(entity);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetUpdateById), new { id = entity.Id }, MapToDto(entity));
    }

    // PUT: api/GovernmentUpdates/{id}
    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<ActionResult<GovernmentUpdateResponseDto>> UpdateUpdate(int id, [FromBody] UpdateGovernmentUpdateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var entity = await _context.GovernmentUpdates.FindAsync(id);
        if (entity == null)
        {
            return NotFound(new { message = $"Government update with ID {id} not found." });
        }

        entity.Title = dto.Title.Trim();
        entity.Category = dto.Category.Trim();
        entity.Description = dto.Description.Trim();
        entity.Eligibility = dto.Eligibility?.Trim() ?? string.Empty;
        entity.RequiredDocuments = dto.RequiredDocuments?.Trim() ?? string.Empty;
        entity.ApplicationStartDate = dto.ApplicationStartDate;
        entity.ApplicationLastDate = dto.ApplicationLastDate;
        entity.OfficialLink = dto.OfficialLink?.Trim() ?? string.Empty;
        entity.IsImportant = dto.IsImportant;

        if (dto.IsPublished && !entity.IsPublished)
        {
            entity.PublishedAt = DateTime.UtcNow;
        }
        else if (!dto.IsPublished)
        {
            entity.PublishedAt = null;
        }

        entity.IsPublished = dto.IsPublished;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(MapToDto(entity));
    }

    // DELETE: api/GovernmentUpdates/{id}
    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> DeleteUpdate(int id)
    {
        var entity = await _context.GovernmentUpdates.FindAsync(id);
        if (entity == null)
        {
            return NotFound(new { message = $"Government update with ID {id} not found." });
        }

        DeleteAttachmentFileIfExists(entity.AttachmentUrl);

        _context.GovernmentUpdates.Remove(entity);
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Update '{entity.Title}' deleted successfully." });
    }

    // PUT: api/GovernmentUpdates/{id}/publish
    [HttpPut("{id:int}/publish")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> TogglePublish(int id, [FromBody] TogglePublishDto dto)
    {
        var entity = await _context.GovernmentUpdates.FindAsync(id);
        if (entity == null)
        {
            return NotFound(new { message = $"Government update with ID {id} not found." });
        }

        entity.IsPublished = dto.IsPublished;
        entity.PublishedAt = dto.IsPublished ? (entity.PublishedAt ?? DateTime.UtcNow) : null;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = dto.IsPublished ? "Update published to students." : "Update moved to drafts.",
            id = entity.Id,
            isPublished = entity.IsPublished,
            publishedAt = entity.PublishedAt
        });
    }

    // PUT: api/GovernmentUpdates/{id}/important
    [HttpPut("{id:int}/important")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> ToggleImportant(int id, [FromBody] ToggleImportantDto dto)
    {
        var entity = await _context.GovernmentUpdates.FindAsync(id);
        if (entity == null)
        {
            return NotFound(new { message = $"Government update with ID {id} not found." });
        }

        entity.IsImportant = dto.IsImportant;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = dto.IsImportant ? "Marked as important announcement." : "Removed important mark.",
            id = entity.Id,
            isImportant = entity.IsImportant
        });
    }

    // POST: api/GovernmentUpdates/{id}/attachment
    // Upload an image (.jpg, .jpeg, .png, .webp) or notification PDF (.pdf)
    [HttpPost("{id:int}/attachment")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> UploadAttachment(int id, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "Please select an image or PDF file." });
        }

        var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var pdfExtensions = new[] { ".pdf" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        string attachmentType;
        if (imageExtensions.Contains(extension))
        {
            attachmentType = "image";
        }
        else if (pdfExtensions.Contains(extension))
        {
            attachmentType = "pdf";
        }
        else
        {
            return BadRequest(new { message = "Only JPG, PNG, WEBP images or PDF files are allowed." });
        }

        if (file.Length > 10 * 1024 * 1024)
        {
            return BadRequest(new { message = "File size must be 10 MB or less." });
        }

        var entity = await _context.GovernmentUpdates.FindAsync(id);
        if (entity == null)
        {
            return NotFound(new { message = $"Government update with ID {id} not found." });
        }

        var webRoot = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

        var uploadsFolder = Path.Combine(webRoot, "government-updates");
        Directory.CreateDirectory(uploadsFolder);

        // Remove previous attachment if replacing
        DeleteAttachmentFileIfExists(entity.AttachmentUrl);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        entity.AttachmentUrl = $"/government-updates/{fileName}";
        entity.AttachmentType = attachmentType;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Attachment uploaded successfully.",
            attachmentUrl = entity.AttachmentUrl,
            attachmentType = entity.AttachmentType
        });
    }
}

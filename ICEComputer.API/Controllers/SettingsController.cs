using System;
using System.Security.Claims;
using System.Threading.Tasks;
using ICEComputer.API.DTOs;
using ICEComputer.API.Identity;
using ICEComputer.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settingsService;

    public SettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    private string GetActorName() =>
        User.FindFirstValue(ClaimTypes.Name) ??
        User.FindFirstValue(ClaimTypes.MobilePhone) ??
        "SuperAdmin";

    // GET: api/Settings/institute-profile
    [HttpGet("institute-profile")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<ActionResult<InstituteProfileDto>> GetInstituteProfile()
    {
        var result = await _settingsService.GetInstituteProfileAsync();
        return Ok(result);
    }

    // PUT: api/Settings/institute-profile
    [HttpPut("institute-profile")]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<ActionResult<InstituteProfileDto>> UpdateInstituteProfile([FromBody] InstituteProfileDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var updated = await _settingsService.UpdateInstituteProfileAsync(dto, GetActorName());
        return Ok(updated);
    }

    // POST: api/Settings/institute-profile/logo
    [HttpPost("institute-profile/logo")]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<IActionResult> UploadInstituteLogo(IFormFile file)
    {
        try
        {
            var logoUrl = await _settingsService.UploadInstituteLogoAsync(file, GetActorName());
            return Ok(new { logoUrl });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

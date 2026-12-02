using System.Threading.Tasks;
using ICEComputer.API.DTOs;
using Microsoft.AspNetCore.Http;

namespace ICEComputer.API.Services;

public interface ISettingsService
{
    Task<InstituteProfileDto> GetInstituteProfileAsync();
    Task<InstituteProfileDto> UpdateInstituteProfileAsync(InstituteProfileDto dto, string updatedBy);
    Task<string> UploadInstituteLogoAsync(IFormFile file, string updatedBy);
}

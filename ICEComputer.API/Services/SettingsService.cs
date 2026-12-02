using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ICEComputer.API.Data;
using ICEComputer.API.DTOs;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Services;

public class SettingsService : ISettingsService
{
    private const string CategoryInstituteProfile = "InstituteProfile";
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public SettingsService(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private async Task<Dictionary<string, SystemSetting>> GetCategoryMapAsync(string category)
    {
        var items = await _context.SystemSettings
            .Where(s => s.Category == category)
            .ToListAsync();

        return items.ToDictionary(s => s.SettingKey, s => s, StringComparer.OrdinalIgnoreCase);
    }

    private async Task UpsertSettingAsync(string category, string key, string value, string updatedBy)
    {
        var existing = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.Category == category && s.SettingKey == key);

        if (existing == null)
        {
            _context.SystemSettings.Add(new SystemSetting
            {
                Category = category,
                SettingKey = key,
                SettingValue = value,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = updatedBy
            });
        }
        else
        {
            existing.SettingValue = value;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = updatedBy;
        }
    }

    public async Task<InstituteProfileDto> GetInstituteProfileAsync()
    {
        var map = await GetCategoryMapAsync(CategoryInstituteProfile);

        string GetVal(string key, string fallback = "") =>
            map.TryGetValue(key, out var item) ? item.SettingValue : fallback;

        var latest = map.Values.OrderByDescending(v => v.UpdatedAt).FirstOrDefault();

        return new InstituteProfileDto
        {
            InstituteName = GetVal("InstituteName", "ICE Computer Institute"),
            LogoUrl = map.TryGetValue("LogoUrl", out var logo) && !string.IsNullOrWhiteSpace(logo.SettingValue)
                ? logo.SettingValue
                : null,
            Address = GetVal("Address", ""),
            MobileNumber = GetVal("MobileNumber", ""),
            EmailAddress = GetVal("EmailAddress", ""),
            Website = GetVal("Website", ""),
            WorkingHours = GetVal("WorkingHours", "08:00 AM - 08:00 PM (Mon - Sat)"),
            UpdatedAt = latest?.UpdatedAt,
            UpdatedBy = latest?.UpdatedBy
        };
    }

    public async Task<InstituteProfileDto> UpdateInstituteProfileAsync(InstituteProfileDto dto, string updatedBy)
    {
        await UpsertSettingAsync(CategoryInstituteProfile, "InstituteName", dto.InstituteName.Trim(), updatedBy);
        await UpsertSettingAsync(CategoryInstituteProfile, "Address", dto.Address.Trim(), updatedBy);
        await UpsertSettingAsync(CategoryInstituteProfile, "MobileNumber", dto.MobileNumber.Trim(), updatedBy);
        await UpsertSettingAsync(CategoryInstituteProfile, "EmailAddress", dto.EmailAddress?.Trim() ?? string.Empty, updatedBy);
        await UpsertSettingAsync(CategoryInstituteProfile, "Website", dto.Website?.Trim() ?? string.Empty, updatedBy);
        await UpsertSettingAsync(CategoryInstituteProfile, "WorkingHours", dto.WorkingHours.Trim(), updatedBy);

        if (!string.IsNullOrWhiteSpace(dto.LogoUrl))
        {
            await UpsertSettingAsync(CategoryInstituteProfile, "LogoUrl", dto.LogoUrl.Trim(), updatedBy);
        }

        await _context.SaveChangesAsync();
        return await GetInstituteProfileAsync();
    }

    public async Task<string> UploadInstituteLogoAsync(IFormFile file, string updatedBy)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("Please select a valid image file.");

        var allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".webp", ".svg" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
            throw new ArgumentException("Only PNG, JPG, JPEG, WEBP, and SVG files are allowed.");

        if (file.Length > 2 * 1024 * 1024)
            throw new ArgumentException("Logo file size must not exceed 2 MB.");

        var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        var uploadDir = Path.Combine(webRoot, "institute-logo");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"logo_{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var relativeUrl = $"/institute-logo/{fileName}";
        await UpsertSettingAsync(CategoryInstituteProfile, "LogoUrl", relativeUrl, updatedBy);
        await _context.SaveChangesAsync();

        return relativeUrl;
    }
}

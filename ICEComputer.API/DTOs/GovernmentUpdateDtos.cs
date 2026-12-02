using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.DTOs;

public class CreateGovernmentUpdateDto
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required.")]
    [MaxLength(50, ErrorMessage = "Category cannot exceed 50 characters.")]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(4000, ErrorMessage = "Description cannot exceed 4000 characters.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Eligibility { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string RequiredDocuments { get; set; } = string.Empty;

    public DateTime? ApplicationStartDate { get; set; }

    public DateTime? ApplicationLastDate { get; set; }

    [MaxLength(500)]
    public string OfficialLink { get; set; } = string.Empty;

    public bool IsImportant { get; set; } = false;

    public bool IsPublished { get; set; } = false;
}

public class UpdateGovernmentUpdateDto
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required.")]
    [MaxLength(50, ErrorMessage = "Category cannot exceed 50 characters.")]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(4000, ErrorMessage = "Description cannot exceed 4000 characters.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Eligibility { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string RequiredDocuments { get; set; } = string.Empty;

    public DateTime? ApplicationStartDate { get; set; }

    public DateTime? ApplicationLastDate { get; set; }

    [MaxLength(500)]
    public string OfficialLink { get; set; } = string.Empty;

    public bool IsImportant { get; set; } = false;

    public bool IsPublished { get; set; } = false;
}

public class TogglePublishDto
{
    public bool IsPublished { get; set; }
}

public class ToggleImportantDto
{
    public bool IsImportant { get; set; }
}

public class GovernmentUpdateResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Eligibility { get; set; } = string.Empty;
    public string RequiredDocuments { get; set; } = string.Empty;
    public DateTime? ApplicationStartDate { get; set; }
    public DateTime? ApplicationLastDate { get; set; }
    public string OfficialLink { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public string? AttachmentType { get; set; }
    public bool IsImportant { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
}

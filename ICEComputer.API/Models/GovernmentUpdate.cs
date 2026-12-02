using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.Models;

public class GovernmentUpdate
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty; // Job Vacancy, Exam Form, Scholarship, Admission Form, Government Scheme, Other

    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Eligibility { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string RequiredDocuments { get; set; } = string.Empty;

    public DateTime? ApplicationStartDate { get; set; }

    public DateTime? ApplicationLastDate { get; set; }

    [MaxLength(500)]
    public string OfficialLink { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? AttachmentUrl { get; set; }

    [MaxLength(20)]
    public string? AttachmentType { get; set; } // "image" or "pdf"

    public bool IsImportant { get; set; } = false;

    public bool IsPublished { get; set; } = false;

    public DateTime? PublishedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    [MaxLength(150)]
    public string CreatedBy { get; set; } = string.Empty;
}

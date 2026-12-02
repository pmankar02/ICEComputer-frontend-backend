using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using ICEComputer.API.Identity;

namespace ICEComputer.API.Models;

public class Student
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string Mobile { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [Required]
    [MaxLength(10)]
    public string Gender { get; set; } = "Male";

    [Required]
    [MaxLength(100)]
    public string Course { get; set; } = string.Empty;

    public DateTime AdmissionDate { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    public string? PhotoUrl { get; set; }

    [MaxLength(450)]
    public string? ApplicationUserId { get; set; }

    [JsonIgnore]
    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }
}

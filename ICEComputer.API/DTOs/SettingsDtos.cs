using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.DTOs;

public class InstituteProfileDto
{
    [Required(ErrorMessage = "Institute Name is required.")]
    [MaxLength(150)]
    public string InstituteName { get; set; } = "ICE Computer Institute";

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    [Required(ErrorMessage = "Address is required.")]
    [MaxLength(400)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile Number is required.")]
    [RegularExpression(@"^[0-9+\-\s]{10,15}$", ErrorMessage = "Enter a valid mobile number (10-15 digits).")]
    public string MobileNumber { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(150)]
    public string? EmailAddress { get; set; }

    [MaxLength(200)]
    public string? Website { get; set; }

    [MaxLength(150)]
    public string WorkingHours { get; set; } = "08:00 AM - 08:00 PM (Mon - Sat)";

    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

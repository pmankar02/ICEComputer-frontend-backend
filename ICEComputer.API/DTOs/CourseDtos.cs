using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.DTOs;

public class CreateCourseDto
{
    [Required(ErrorMessage = "Course name is required.")]
    [MaxLength(100, ErrorMessage = "Course name cannot exceed 100 characters.")]
    public string CourseName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course code is required.")]
    [MaxLength(20, ErrorMessage = "Course code cannot exceed 20 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course duration is required.")]
    [MaxLength(50, ErrorMessage = "Duration cannot exceed 50 characters.")]
    public string Duration { get; set; } = string.Empty;

    [Range(0, 1000000, ErrorMessage = "Course fees must be between 0 and 1,000,000.")]
    public decimal CourseFees { get; set; }

    [MaxLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = "Active";
}

public class UpdateCourseDto
{
    [Required(ErrorMessage = "Course name is required.")]
    [MaxLength(100, ErrorMessage = "Course name cannot exceed 100 characters.")]
    public string CourseName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course code is required.")]
    [MaxLength(20, ErrorMessage = "Course code cannot exceed 20 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course duration is required.")]
    [MaxLength(50, ErrorMessage = "Duration cannot exceed 50 characters.")]
    public string Duration { get; set; } = string.Empty;

    [Range(0, 1000000, ErrorMessage = "Course fees must be between 0 and 1,000,000.")]
    public decimal CourseFees { get; set; }

    [MaxLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = "Active";
}

public class UpdateCourseStatusDto
{
    [Required(ErrorMessage = "Status is required.")]
    [RegularExpression("^(Active|Inactive)$", ErrorMessage = "Status must be either 'Active' or 'Inactive'.")]
    public string Status { get; set; } = "Active";
}

public class CourseResponseDto
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public decimal CourseFees { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

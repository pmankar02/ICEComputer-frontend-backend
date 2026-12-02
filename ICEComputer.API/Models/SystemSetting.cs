using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.Models;

public class SystemSetting
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(60)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string SettingKey { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string SettingValue { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(150)]
    public string UpdatedBy { get; set; } = string.Empty;
}

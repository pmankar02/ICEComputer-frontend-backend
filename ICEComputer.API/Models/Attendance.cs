
using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.Models
{
    public class Attendance
    {
        public int Id { get; set; }

        public int StudentId { get; set; }

        public DateTime AttendanceDate { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Present";

        public string? Remarks { get; set; }
    }
}

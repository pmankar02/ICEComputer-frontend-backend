
using System;
using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.Models
{
    public class FeePayment
    {
        public int Id { get; set; }

        [Required]
        public int StudentFeeId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal AmountPaid { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        [MaxLength(100)]
        public string PaymentMode { get; set; } = "Cash";

        [MaxLength(250)]
        public string? Notes { get; set; }
    }
}

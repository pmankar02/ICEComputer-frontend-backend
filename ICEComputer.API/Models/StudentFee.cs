
using System;

namespace ICEComputer.API.Models
{
	public class StudentFee
	{
		public int Id { get; set; }

		public int StudentId { get; set; }

		public decimal TotalFees { get; set; }

		public decimal PaidFees { get; set; }

		public decimal RemainingFees => TotalFees - PaidFees;

		public DateTime CreatedDate { get; set; } = DateTime.Now;
	}
}
;
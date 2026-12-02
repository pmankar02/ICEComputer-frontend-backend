
using ICEComputer.API.Data;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FeePaymentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public FeePaymentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/FeePayments/fee/1
        [HttpGet("fee/{studentFeeId:int}")]
        public async Task<IActionResult> GetPayments(int studentFeeId)
        {
            var payments = await _context.FeePayments
                .AsNoTracking()
                .Where(p => p.StudentFeeId == studentFeeId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return Ok(payments);
        }


        // GET: api/FeePayments/all
        [HttpGet("all")]
        public async Task<IActionResult> GetAllPayments()
        {
            var payments = await (
                from payment in _context.FeePayments.AsNoTracking()
                join fee in _context.StudentFees.AsNoTracking()
                    on payment.StudentFeeId equals fee.Id
                join student in _context.Students.AsNoTracking()
                    on fee.StudentId equals student.Id
                orderby payment.PaymentDate descending
                select new
                {
                    payment.Id,
                    payment.StudentFeeId,
                    StudentName = student.Name,
                    StudentId = student.Id,
                    Course = student.Course,
                    payment.AmountPaid,
                    payment.PaymentDate,
                    payment.PaymentMode,
                    payment.Notes
                }
            ).ToListAsync();

            return Ok(payments);
        }


        // POST: api/FeePayments
        [HttpPost]
        public async Task<IActionResult> AddPayment(FeePayment payment)
        {
            if (payment.StudentFeeId <= 0 || payment.AmountPaid <= 0)
                return BadRequest("Valid fee record ID and payment amount are required.");

            var fee = await _context.StudentFees
                .FirstOrDefaultAsync(f => f.Id == payment.StudentFeeId);

            if (fee == null)
                return NotFound("Fee record not found.");

            if (payment.AmountPaid > fee.RemainingFees)
                return BadRequest("Payment cannot exceed the remaining fees.");

            fee.PaidFees += payment.AmountPaid;
            payment.Id = 0;
            payment.PaymentDate = DateTime.Now;

            _context.FeePayments.Add(payment);
            await _context.SaveChangesAsync();

            return Ok(payment);
        }
    }
}

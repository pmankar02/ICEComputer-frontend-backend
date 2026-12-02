
using ICEComputer.API.Data;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentFeesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StudentFeesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/StudentFees
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetStudentFees()
        {
            var fees = await _context.StudentFees
                .AsNoTracking()
                .Join(
                    _context.Students.AsNoTracking(),
                    fee => fee.StudentId,
                    student => student.Id,
                    (fee, student) => new
                    {
                        fee.Id,
                        fee.StudentId,
                        StudentName = student.Name,
                        fee.TotalFees,
                        fee.PaidFees,
                        fee.RemainingFees,
                        fee.CreatedDate
                    })
                .ToListAsync();

            return Ok(fees);
        }

        // GET: api/StudentFees/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<StudentFee>> GetStudentFee(int id)
        {
            var fee = await _context.StudentFees.FindAsync(id);

            if (fee == null)
                return NotFound();

            return Ok(fee);
        }


        // PUT: api/StudentFees/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateStudentFee(
            int id, StudentFee studentFee)
        {
            if (id != studentFee.Id)
                return BadRequest("Fee ID mismatch.");

            var existingFee = await _context.StudentFees.FindAsync(id);

            if (existingFee == null)
                return NotFound("Fee record not found.");

            if (studentFee.TotalFees < 0 ||
                studentFee.PaidFees < 0 ||
                studentFee.PaidFees > studentFee.TotalFees)
            {
                return BadRequest("Invalid fee amounts.");
            }

            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == studentFee.StudentId);

            if (!studentExists)
                return BadRequest("Student not found.");

            existingFee.StudentId = studentFee.StudentId;
            existingFee.TotalFees = studentFee.TotalFees;
            existingFee.PaidFees = studentFee.PaidFees;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/StudentFees/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteStudentFee(int id)
        {
            var fee = await _context.StudentFees.FindAsync(id);

            if (fee == null)
                return NotFound("Fee record not found.");

            _context.StudentFees.Remove(fee);
            await _context.SaveChangesAsync();

            return NoContent();
        }



        // POST: api/StudentFees
        [HttpPost]
        public async Task<ActionResult<StudentFee>> CreateStudentFee(
            StudentFee fee)
        {
            if (fee.TotalFees < 0 ||
                fee.PaidFees < 0 ||
                fee.PaidFees > fee.TotalFees)
            {
                return BadRequest(
                    "Fees must be non-negative, and paid fees cannot exceed total fees.");
            }

            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == fee.StudentId);

            if (!studentExists)
                return BadRequest("Student not found.");

            fee.Id = 0;
            fee.CreatedDate = DateTime.Now;

            // Save the new fee record
            _context.StudentFees.Add(fee);
            await _context.SaveChangesAsync();

            // Add payment history only when Paid Fees is greater than zero
            if (fee.PaidFees > 0)
            {
                var payment = new FeePayment
                {
                    StudentFeeId = fee.Id,
                    AmountPaid = fee.PaidFees,
                    PaymentDate = DateTime.Now
                };

                _context.FeePayments.Add(payment);
                await _context.SaveChangesAsync();
            }

            return CreatedAtAction(
                nameof(GetStudentFee),
                new { id = fee.Id },
                fee);
        }

    }
}

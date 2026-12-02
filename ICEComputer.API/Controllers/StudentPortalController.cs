using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ICEComputer.API.Data;
using ICEComputer.API.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleConstants.Student)]
public class StudentPortalController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public StudentPortalController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string? GetLoggedInUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task<Models.Student?> GetLoggedInStudentAsync()
    {
        var userId = GetLoggedInUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);
    }

    // GET: api/StudentPortal/my-profile
    [HttpGet("my-profile")]
    public async Task<IActionResult> GetMyProfile()
    {
        var student = await GetLoggedInStudentAsync();
        if (student == null)
        {
            return NotFound(new { message = "Student profile not found for this login account." });
        }

        var enrolledCourse = await _context.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CourseName.ToLower() == student.Course.ToLower());

        return Ok(new
        {
            student.Id,
            student.Name,
            student.Mobile,
            student.Email,
            student.Address,
            student.Gender,
            student.Course,
            student.AdmissionDate,
            student.IsActive,
            student.PhotoUrl,
            courseDetails = enrolledCourse == null
                ? null
                : new
                {
                    enrolledCourse.CourseId,
                    enrolledCourse.CourseName,
                    enrolledCourse.CourseCode,
                    enrolledCourse.Duration,
                    enrolledCourse.CourseFees,
                    enrolledCourse.Description,
                    enrolledCourse.Status
                }
        });
    }

    // GET: api/StudentPortal/my-fees
    [HttpGet("my-fees")]
    public async Task<IActionResult> GetMyFees()
    {
        var student = await GetLoggedInStudentAsync();
        if (student == null)
        {
            return NotFound(new { message = "Student profile not found for this login account." });
        }

        var feeRecord = await _context.StudentFees
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.StudentId == student.Id);

        if (feeRecord == null)
        {
            return Ok(new
            {
                hasFeeRecord = false,
                totalFees = 0m,
                paidFees = 0m,
                remainingFees = 0m,
                payments = Array.Empty<object>()
            });
        }

        var payments = await _context.FeePayments
            .AsNoTracking()
            .Where(p => p.StudentFeeId == feeRecord.Id)
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new
            {
                p.Id,
                p.AmountPaid,
                p.PaymentDate,
                p.PaymentMode,
                p.Notes
            })
            .ToListAsync();

        return Ok(new
        {
            hasFeeRecord = true,
            feeRecord.Id,
            feeRecord.TotalFees,
            feeRecord.PaidFees,
            feeRecord.RemainingFees,
            feeRecord.CreatedDate,
            payments
        });
    }

    // GET: api/StudentPortal/my-attendance
    [HttpGet("my-attendance")]
    public async Task<IActionResult> GetMyAttendance()
    {
        var student = await GetLoggedInStudentAsync();
        if (student == null)
        {
            return NotFound(new { message = "Student profile not found for this login account." });
        }

        var records = await _context.Attendances
            .AsNoTracking()
            .Where(a => a.StudentId == student.Id)
            .OrderByDescending(a => a.AttendanceDate)
            .Select(a => new
            {
                a.Id,
                a.AttendanceDate,
                a.Status,
                a.Remarks
            })
            .ToListAsync();

        var totalDays = records.Count;
        var presentDays = records.Count(r =>
            r.Status.Equals("Present", StringComparison.OrdinalIgnoreCase));
        var absentDays = records.Count(r =>
            r.Status.Equals("Absent", StringComparison.OrdinalIgnoreCase));
        var percentage = totalDays > 0
            ? Math.Round((double)presentDays / totalDays * 100, 1)
            : 0;

        return Ok(new
        {
            totalDays,
            presentDays,
            absentDays,
            attendancePercentage = percentage,
            records
        });
    }
}


using ICEComputer.API.Data;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AttendanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Attendance
        [HttpGet]
        public async Task<IActionResult> GetAttendance()
        {
            var attendance = await (
                from a in _context.Attendances.AsNoTracking()
                join s in _context.Students.AsNoTracking()
                    on a.StudentId equals s.Id
                orderby a.AttendanceDate descending
                select new
                {
                    a.Id,
                    a.StudentId,
                    StudentName = s.Name,
                    s.Course,
                    a.AttendanceDate,
                    a.Status,
                    a.Remarks
                }
            ).ToListAsync();

            return Ok(attendance);
        }

        // GET: api/Attendance/date/2026-10-30
        [HttpGet("date/{date}")]
        public async Task<IActionResult> GetAttendanceByDate(DateTime date)
        {
            var attendance = await (
                from a in _context.Attendances.AsNoTracking()
                join s in _context.Students.AsNoTracking()
                    on a.StudentId equals s.Id
                where a.AttendanceDate.Date == date.Date
                select new
                {
                    a.Id,
                    a.StudentId,
                    StudentName = s.Name,
                    s.Course,
                    a.AttendanceDate,
                    a.Status,
                    a.Remarks
                }
            ).ToListAsync();

            return Ok(attendance);
        }

        // POST: api/Attendance
        [HttpPost]
        public async Task<IActionResult> MarkAttendance(Attendance attendance)
        {
            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == attendance.StudentId);

            if (!studentExists)
                return BadRequest("Student not found.");

            if (!new[] { "Present", "Absent", "Late" }
                .Contains(attendance.Status))
            {
                return BadRequest("Invalid attendance status.");
            }

            var alreadyMarked = await _context.Attendances
                .AnyAsync(a =>
                    a.StudentId == attendance.StudentId &&
                    a.AttendanceDate.Date == attendance.AttendanceDate.Date);

            if (alreadyMarked)
                return BadRequest("Attendance already marked for this student.");

            attendance.Id = 0;

            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();

            return Ok(attendance);
        }


        // PUT: api/Attendance/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateAttendance(
            int id, Attendance attendance)
        {
            if (id != attendance.Id)
                return BadRequest("Attendance ID mismatch.");

            var existingAttendance = await _context.Attendances
                .FindAsync(id);

            if (existingAttendance == null)
                return NotFound("Attendance record not found.");

            if (!new[] { "Present", "Absent", "Late" }
                .Contains(attendance.Status))
            {
                return BadRequest("Invalid attendance status.");
            }

            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == attendance.StudentId);

            if (!studentExists)
                return BadRequest("Student not found.");

            existingAttendance.Status = attendance.Status;
            existingAttendance.Remarks = attendance.Remarks;

            await _context.SaveChangesAsync();

            return Ok(existingAttendance);
        }
    }
}

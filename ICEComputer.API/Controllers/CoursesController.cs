using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ICEComputer.API.Data;
using ICEComputer.API.DTOs;
using ICEComputer.API.Identity;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CoursesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/Courses
    // Accessible by SuperAdmin, AdminStaff, Faculty (view all) and Student (view active only)
    [HttpGet]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Faculty},{RoleConstants.Student}")]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> GetCourses(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null)
    {
        var query = _context.Courses.AsNoTracking().AsQueryable();

        // If the user is a student, only show active courses
        var isStudentOnly = User.IsInRole(RoleConstants.Student) &&
                            !User.IsInRole(RoleConstants.SuperAdmin) &&
                            !User.IsInRole(RoleConstants.AdminStaff) &&
                            !User.IsInRole(RoleConstants.Faculty);

        if (isStudentOnly)
        {
            query = query.Where(c => c.Status == "Active");
        }
        else if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(c => c.Status.ToLower() == status.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLower();
            query = query.Where(c =>
                c.CourseName.ToLower().Contains(searchLower) ||
                c.CourseCode.ToLower().Contains(searchLower) ||
                c.Description.ToLower().Contains(searchLower));
        }

        var courses = await query
            .OrderBy(c => c.CourseName)
            .Select(c => new CourseResponseDto
            {
                CourseId = c.CourseId,
                CourseName = c.CourseName,
                CourseCode = c.CourseCode,
                Duration = c.Duration,
                CourseFees = c.CourseFees,
                Description = c.Description,
                Status = c.Status,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            })
            .ToListAsync();

        return Ok(courses);
    }

    // GET: api/Courses/{id}
    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Faculty},{RoleConstants.Student}")]
    public async Task<ActionResult<CourseResponseDto>> GetCourseById(int id)
    {
        var course = await _context.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CourseId == id);

        if (course == null)
        {
            return NotFound(new { message = $"Course with ID {id} not found." });
        }

        var isStudentOnly = User.IsInRole(RoleConstants.Student) &&
                            !User.IsInRole(RoleConstants.SuperAdmin) &&
                            !User.IsInRole(RoleConstants.AdminStaff) &&
                            !User.IsInRole(RoleConstants.Faculty);

        if (isStudentOnly && !course.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new { message = $"Course with ID {id} not found or inactive." });
        }

        var response = new CourseResponseDto
        {
            CourseId = course.CourseId,
            CourseName = course.CourseName,
            CourseCode = course.CourseCode,
            Duration = course.Duration,
            CourseFees = course.CourseFees,
            Description = course.Description,
            Status = course.Status,
            CreatedAt = course.CreatedAt,
            UpdatedAt = course.UpdatedAt
        };

        return Ok(response);
    }

    // POST: api/Courses
    // Only SuperAdmin can add courses
    [HttpPost]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<ActionResult<CourseResponseDto>> CreateCourse([FromBody] CreateCourseDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var normalizedCode = dto.CourseCode.Trim().ToUpper();

        var codeExists = await _context.Courses
            .AnyAsync(c => c.CourseCode.ToUpper() == normalizedCode);

        if (codeExists)
        {
            return Conflict(new { message = $"A course with code '{normalizedCode}' already exists." });
        }

        var course = new Course
        {
            CourseName = dto.CourseName.Trim(),
            CourseCode = normalizedCode,
            Duration = dto.Duration.Trim(),
            CourseFees = dto.CourseFees,
            Description = dto.Description?.Trim() ?? string.Empty,
            Status = string.IsNullOrWhiteSpace(dto.Status) ? "Active" : dto.Status.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        var responseDto = new CourseResponseDto
        {
            CourseId = course.CourseId,
            CourseName = course.CourseName,
            CourseCode = course.CourseCode,
            Duration = course.Duration,
            CourseFees = course.CourseFees,
            Description = course.Description,
            Status = course.Status,
            CreatedAt = course.CreatedAt,
            UpdatedAt = course.UpdatedAt
        };

        return CreatedAtAction(nameof(GetCourseById), new { id = course.CourseId }, responseDto);
    }

    // PUT: api/Courses/{id}
    // Only SuperAdmin can edit courses
    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<ActionResult<CourseResponseDto>> UpdateCourse(int id, [FromBody] UpdateCourseDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound(new { message = $"Course with ID {id} not found." });
        }

        var normalizedCode = dto.CourseCode.Trim().ToUpper();

        var duplicateCode = await _context.Courses
            .AnyAsync(c => c.CourseId != id && c.CourseCode.ToUpper() == normalizedCode);

        if (duplicateCode)
        {
            return Conflict(new { message = $"Another course with code '{normalizedCode}' already exists." });
        }

        course.CourseName = dto.CourseName.Trim();
        course.CourseCode = normalizedCode;
        course.Duration = dto.Duration.Trim();
        course.CourseFees = dto.CourseFees;
        course.Description = dto.Description?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(dto.Status))
        {
            course.Status = dto.Status.Trim();
        }
        course.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var responseDto = new CourseResponseDto
        {
            CourseId = course.CourseId,
            CourseName = course.CourseName,
            CourseCode = course.CourseCode,
            Duration = course.Duration,
            CourseFees = course.CourseFees,
            Description = course.Description,
            Status = course.Status,
            CreatedAt = course.CreatedAt,
            UpdatedAt = course.UpdatedAt
        };

        return Ok(responseDto);
    }

    // DELETE: api/Courses/{id}
    // Only SuperAdmin can delete courses
    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound(new { message = $"Course with ID {id} not found." });
        }

        // Integrity check: prevent deletion if students are enrolled in this course
        var isEnrolled = await _context.Students
            .AnyAsync(s => s.Course.ToLower() == course.CourseName.ToLower());

        if (isEnrolled)
        {
            return BadRequest(new
            {
                message = $"Cannot delete '{course.CourseName}' because students are currently enrolled in it. You can deactivate the course instead."
            });
        }

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Course '{course.CourseName}' was deleted successfully." });
    }

    // PUT: api/Courses/{id}/status
    // Only SuperAdmin can change course status
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<IActionResult> UpdateCourseStatus(int id, [FromBody] UpdateCourseStatusDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound(new { message = $"Course with ID {id} not found." });
        }

        course.Status = dto.Status;
        course.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"Course status successfully changed to {course.Status}.",
            courseId = course.CourseId,
            status = course.Status
        });
    }
}


using ICEComputer.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentInsightsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public StudentInsightsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/StudentInsights/summary
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var totalStudents = await _context.Students.CountAsync();

        var activeStudents = await _context.Students
            .CountAsync(s => s.IsActive);

        var inactiveStudents = totalStudents - activeStudents;

        var maleStudents = await _context.Students
            .CountAsync(s => s.Gender == "Male");

        var femaleStudents = await _context.Students
            .CountAsync(s => s.Gender == "Female");

        var otherStudents = await _context.Students
            .CountAsync(s => s.Gender == "Other");

        return Ok(new
        {
            totalStudents,
            activeStudents,
            inactiveStudents,
            genderWise = new
            {
                maleStudents,
                femaleStudents,
                otherStudents
            }
        });
    }

    // GET: api/StudentInsights/course-wise
    [HttpGet("course-wise")]
    public async Task<IActionResult> GetCourseWise()
    {
        var result = await _context.Students
            .AsNoTracking()
            .GroupBy(s => s.Course)
            .Select(g => new
            {
                course = g.Key,
                studentCount = g.Count()
            })
            .OrderByDescending(x => x.studentCount)
            .ToListAsync();

        return Ok(result);
    }

    // GET: api/StudentInsights/monthly-admissions
    [HttpGet("monthly-admissions")
    ]
    public async Task<IActionResult> GetMonthlyAdmissions()
    {
        var result = await _context.Students
            .AsNoTracking()
            .GroupBy(s => new
            {
                s.AdmissionDate.Year,
                s.AdmissionDate.Month
            })
            .Select(g => new
            {
                year = g.Key.Year,
                month = g.Key.Month,
                studentCount = g.Count()
            })
            .OrderBy(x => x.year)
            .ThenBy(x => x.month)
            .ToListAsync();

        return Ok(result);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ICEComputer.API.Data;
using ICEComputer.API.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static (int Page, int PageSize) NormalizePagination(ReportFilterDto filter)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize < 1 ? 25 : Math.Min(filter.PageSize, 200);
        return (page, pageSize);
    }

    public async Task<StudentReportResponseDto> GetStudentReportAsync(ReportFilterDto filter)
    {
        var (page, pageSize) = NormalizePagination(filter);
        var query = _context.Students.AsNoTracking().AsQueryable();

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(s => s.AdmissionDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(s => s.AdmissionDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Course) &&
            !filter.Course.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var courseLower = filter.Course.Trim().ToLower();
            query = query.Where(s => s.Course.ToLower() == courseLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            if (filter.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => s.IsActive);
            else if (filter.Status.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => !s.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Mobile.ToLower().Contains(search) ||
                (s.Email != null && s.Email.ToLower().Contains(search)) ||
                s.Course.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync();
        var activeCount = await query.CountAsync(s => s.IsActive);
        var inactiveCount = totalCount - activeCount;

        var courseBreakdown = await query
            .GroupBy(s => s.Course)
            .Select(g => new CourseCountDto
            {
                CourseName = string.IsNullOrEmpty(g.Key) ? "Unassigned" : g.Key,
                StudentCount = g.Count(),
                ActiveCount = g.Count(x => x.IsActive),
                InactiveCount = g.Count(x => !x.IsActive)
            })
            .OrderByDescending(c => c.StudentCount)
            .ToListAsync();

        var items = await query
            .OrderByDescending(s => s.AdmissionDate)
            .ThenBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new StudentReportRowDto
            {
                StudentId = s.Id,
                Name = s.Name,
                Mobile = s.Mobile,
                Email = s.Email,
                Gender = s.Gender,
                Course = s.Course,
                AdmissionDate = s.AdmissionDate,
                IsActive = s.IsActive
            })
            .ToListAsync();

        return new StudentReportResponseDto
        {
            Summary = new StudentReportSummaryDto
            {
                TotalStudents = totalCount,
                ActiveStudents = activeCount,
                InactiveStudents = inactiveCount,
                DistinctCourses = courseBreakdown.Count,
                CourseBreakdown = courseBreakdown
            },
            Data = new PagedReportResult<StudentReportRowDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            }
        };
    }

    public async Task<AdmissionReportResponseDto> GetAdmissionReportAsync(ReportFilterDto filter)
    {
        var (page, pageSize) = NormalizePagination(filter);
        var query = _context.Students.AsNoTracking().AsQueryable();

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(s => s.AdmissionDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(s => s.AdmissionDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Course) &&
            !filter.Course.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var courseLower = filter.Course.Trim().ToLower();
            query = query.Where(s => s.Course.ToLower() == courseLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            if (filter.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => s.IsActive);
            else if (filter.Status.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => !s.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Mobile.ToLower().Contains(search) ||
                s.Course.ToLower().Contains(search));
        }

        var todayStart = DateTime.UtcNow.Date;
        var tomorrowStart = todayStart.AddDays(1);
        var monthStart = new DateTime(todayStart.Year, todayStart.Month, 1);

        var totalCount = await query.CountAsync();
        var todayCount = await query.CountAsync(s => s.AdmissionDate >= todayStart && s.AdmissionDate < tomorrowStart);
        var monthCount = await query.CountAsync(s => s.AdmissionDate >= monthStart && s.AdmissionDate < tomorrowStart);

        var courseWise = await query
            .GroupBy(s => s.Course)
            .Select(g => new CourseCountDto
            {
                CourseName = string.IsNullOrEmpty(g.Key) ? "Unassigned" : g.Key,
                StudentCount = g.Count(),
                ActiveCount = g.Count(x => x.IsActive),
                InactiveCount = g.Count(x => !x.IsActive)
            })
            .OrderByDescending(c => c.StudentCount)
            .ToListAsync();

        var monthlyRaw = await query
            .GroupBy(s => new { s.AdmissionDate.Year, s.AdmissionDate.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .Take(12)
            .ToListAsync();

        var monthlyTrend = monthlyRaw
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .Select(x => new AdmissionPeriodStatDto
            {
                Period = $"{new DateTime(x.Year, x.Month, 1):MMM yyyy}",
                Count = x.Count
            })
            .ToList();

        var items = await query
            .OrderByDescending(s => s.AdmissionDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new AdmissionReportRowDto
            {
                StudentId = s.Id,
                StudentName = s.Name,
                Mobile = s.Mobile,
                Course = s.Course,
                AdmissionDate = s.AdmissionDate,
                Status = s.IsActive ? "Active" : "Inactive"
            })
            .ToListAsync();

        return new AdmissionReportResponseDto
        {
            Summary = new AdmissionReportSummaryDto
            {
                TotalAdmissions = totalCount,
                TodayAdmissions = todayCount,
                ThisMonthAdmissions = monthCount,
                CourseWiseAdmissions = courseWise,
                MonthlyTrend = monthlyTrend
            },
            Data = new PagedReportResult<AdmissionReportRowDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            }
        };
    }

    public async Task<FeesReportResponseDto> GetFeesReportAsync(ReportFilterDto filter, string? studentUserId = null)
    {
        var (page, pageSize) = NormalizePagination(filter);

        var feeQuery = from f in _context.StudentFees.AsNoTracking()
                       join s in _context.Students.AsNoTracking() on f.StudentId equals s.Id
                       select new { Fee = f, Student = s };

        if (!string.IsNullOrWhiteSpace(studentUserId))
        {
            feeQuery = feeQuery.Where(x => x.Student.ApplicationUserId == studentUserId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Course) &&
            !filter.Course.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var courseLower = filter.Course.Trim().ToLower();
            feeQuery = feeQuery.Where(x => x.Student.Course.ToLower() == courseLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            feeQuery = feeQuery.Where(x =>
                x.Student.Name.ToLower().Contains(search) ||
                x.Student.Mobile.ToLower().Contains(search) ||
                x.Student.Course.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var statusLower = filter.Status.Trim().ToLower();
            if (statusLower == "paid")
                feeQuery = feeQuery.Where(x => x.Fee.TotalFees - x.Fee.PaidFees <= 0 && x.Fee.TotalFees > 0);
            else if (statusLower == "partial")
                feeQuery = feeQuery.Where(x => x.Fee.PaidFees > 0 && x.Fee.TotalFees - x.Fee.PaidFees > 0);
            else if (statusLower == "pending" || statusLower == "unpaid")
                feeQuery = feeQuery.Where(x => x.Fee.PaidFees == 0 && x.Fee.TotalFees > 0);
        }

        var feeList = await feeQuery.ToListAsync();

        var totalFees = feeList.Sum(x => x.Fee.TotalFees);
        var totalPaid = feeList.Sum(x => x.Fee.PaidFees);
        var totalPending = feeList.Sum(x => Math.Max(0, x.Fee.TotalFees - x.Fee.PaidFees));
        var partialCount = feeList.Count(x => x.Fee.PaidFees > 0 && (x.Fee.TotalFees - x.Fee.PaidFees) > 0);

        var courseWiseFees = feeList
            .GroupBy(x => string.IsNullOrEmpty(x.Student.Course) ? "Unassigned" : x.Student.Course)
            .Select(g => new CourseFeeSummaryDto
            {
                CourseName = g.Key,
                StudentCount = g.Count(),
                TotalFees = g.Sum(i => i.Fee.TotalFees),
                PaidFees = g.Sum(i => i.Fee.PaidFees),
                PendingFees = g.Sum(i => Math.Max(0, i.Fee.TotalFees - i.Fee.PaidFees))
            })
            .OrderByDescending(c => c.TotalFees)
            .ToList();

        var studentFeeRows = feeList
            .OrderByDescending(x => x.Fee.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x =>
            {
                var rem = Math.Max(0, x.Fee.TotalFees - x.Fee.PaidFees);
                var status = rem <= 0 && x.Fee.TotalFees > 0
                    ? "Paid"
                    : x.Fee.PaidFees > 0
                        ? "Partial"
                        : "Pending";

                return new StudentFeeReportRowDto
                {
                    StudentId = x.Student.Id,
                    StudentName = x.Student.Name,
                    Mobile = x.Student.Mobile,
                    Course = x.Student.Course,
                    TotalFees = x.Fee.TotalFees,
                    PaidFees = x.Fee.PaidFees,
                    RemainingFees = rem,
                    PaymentStatus = status,
                    CreatedDate = x.Fee.CreatedDate
                };
            })
            .ToList();

        // Date-wise Payments
        var paymentQuery = from p in _context.FeePayments.AsNoTracking()
                           join f in _context.StudentFees.AsNoTracking() on p.StudentFeeId equals f.Id
                           join s in _context.Students.AsNoTracking() on f.StudentId equals s.Id
                           select new { Payment = p, Student = s };

        if (!string.IsNullOrWhiteSpace(studentUserId))
        {
            paymentQuery = paymentQuery.Where(x => x.Student.ApplicationUserId == studentUserId);
        }

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            paymentQuery = paymentQuery.Where(x => x.Payment.PaymentDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            paymentQuery = paymentQuery.Where(x => x.Payment.PaymentDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Course) &&
            !filter.Course.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var courseLower = filter.Course.Trim().ToLower();
            paymentQuery = paymentQuery.Where(x => x.Student.Course.ToLower() == courseLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            paymentQuery = paymentQuery.Where(x =>
                x.Student.Name.ToLower().Contains(search) ||
                x.Student.Mobile.ToLower().Contains(search) ||
                x.Payment.PaymentMode.ToLower().Contains(search));
        }

        var paymentTotalCount = await paymentQuery.CountAsync();
        var paymentItems = await paymentQuery
            .OrderByDescending(x => x.Payment.PaymentDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new FeePaymentReportRowDto
            {
                PaymentId = x.Payment.Id,
                StudentId = x.Student.Id,
                StudentName = x.Student.Name,
                Course = x.Student.Course,
                AmountPaid = x.Payment.AmountPaid,
                PaymentDate = x.Payment.PaymentDate,
                PaymentMode = x.Payment.PaymentMode,
                Notes = x.Payment.Notes
            })
            .ToListAsync();

        return new FeesReportResponseDto
        {
            Summary = new FeesReportSummaryDto
            {
                TotalFees = totalFees,
                TotalPaidFees = totalPaid,
                PendingFees = totalPending,
                PartialPaymentCount = partialCount,
                CourseWiseFees = courseWiseFees
            },
            StudentFees = new PagedReportResult<StudentFeeReportRowDto>
            {
                Items = studentFeeRows,
                TotalCount = feeList.Count,
                Page = page,
                PageSize = pageSize
            },
            Payments = new PagedReportResult<FeePaymentReportRowDto>
            {
                Items = paymentItems,
                TotalCount = paymentTotalCount,
                Page = page,
                PageSize = pageSize
            }
        };
    }

    public async Task<AttendanceReportResponseDto> GetAttendanceReportAsync(ReportFilterDto filter, string? studentUserId = null)
    {
        var (page, pageSize) = NormalizePagination(filter);

        var query = from a in _context.Attendances.AsNoTracking()
                    join s in _context.Students.AsNoTracking() on a.StudentId equals s.Id
                    select new { Attendance = a, Student = s };

        if (!string.IsNullOrWhiteSpace(studentUserId))
        {
            query = query.Where(x => x.Student.ApplicationUserId == studentUserId);
        }

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(x => x.Attendance.AttendanceDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.Attendance.AttendanceDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Course) &&
            !filter.Course.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var courseLower = filter.Course.Trim().ToLower();
            query = query.Where(x => x.Student.Course.ToLower() == courseLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var statusLower = filter.Status.Trim().ToLower();
            query = query.Where(x => x.Attendance.Status.ToLower() == statusLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(x =>
                x.Student.Name.ToLower().Contains(search) ||
                x.Student.Mobile.ToLower().Contains(search) ||
                x.Student.Course.ToLower().Contains(search));
        }

        var allRecords = await query
            .Select(x => new
            {
                x.Attendance.Id,
                x.Attendance.StudentId,
                StudentName = x.Student.Name,
                x.Student.Course,
                x.Attendance.AttendanceDate,
                x.Attendance.Status,
                x.Attendance.Remarks
            })
            .ToListAsync();

        var today = DateTime.UtcNow.Date;
        var totalRecords = allRecords.Count;
        var todayMarked = allRecords.Count(r => r.AttendanceDate.Date == today);
        var presentCount = allRecords.Count(r => r.Status.Equals("Present", StringComparison.OrdinalIgnoreCase));
        var absentCount = allRecords.Count(r => r.Status.Equals("Absent", StringComparison.OrdinalIgnoreCase));
        var lateCount = allRecords.Count(r => r.Status.Equals("Late", StringComparison.OrdinalIgnoreCase));
        var percentage = totalRecords > 0 ? Math.Round((double)presentCount / totalRecords * 100, 1) : 0;

        var courseWise = allRecords
            .GroupBy(r => string.IsNullOrEmpty(r.Course) ? "Unassigned" : r.Course)
            .Select(g =>
            {
                var total = g.Count();
                var present = g.Count(x => x.Status.Equals("Present", StringComparison.OrdinalIgnoreCase));
                var absent = g.Count(x => x.Status.Equals("Absent", StringComparison.OrdinalIgnoreCase));
                var late = g.Count(x => x.Status.Equals("Late", StringComparison.OrdinalIgnoreCase));
                return new CourseAttendanceSummaryDto
                {
                    CourseName = g.Key,
                    TotalMarked = total,
                    PresentCount = present,
                    AbsentCount = absent,
                    LateCount = late,
                    AttendancePercentage = total > 0 ? Math.Round((double)present / total * 100, 1) : 0
                };
            })
            .OrderByDescending(c => c.TotalMarked)
            .ToList();

        var items = allRecords
            .OrderByDescending(r => r.AttendanceDate)
            .ThenBy(r => r.StudentName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AttendanceReportRowDto
            {
                AttendanceId = r.Id,
                StudentId = r.StudentId,
                StudentName = r.StudentName,
                Course = r.Course,
                AttendanceDate = r.AttendanceDate,
                Status = r.Status,
                Remarks = r.Remarks
            })
            .ToList();

        return new AttendanceReportResponseDto
        {
            Summary = new AttendanceReportSummaryDto
            {
                TotalRecords = totalRecords,
                TodayMarked = todayMarked,
                PresentCount = presentCount,
                AbsentCount = absentCount,
                LateCount = lateCount,
                AttendancePercentage = percentage,
                CourseWiseAttendance = courseWise
            },
            Data = new PagedReportResult<AttendanceReportRowDto>
            {
                Items = items,
                TotalCount = totalRecords,
                Page = page,
                PageSize = pageSize
            }
        };
    }

    public async Task<CourseReportResponseDto> GetCourseReportAsync(ReportFilterDto filter)
    {
        var (page, pageSize) = NormalizePagination(filter);
        var courseQuery = _context.Courses.AsNoTracking().AsQueryable();

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            courseQuery = courseQuery.Where(c => c.CreatedAt >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            courseQuery = courseQuery.Where(c => c.CreatedAt < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Course) &&
            !filter.Course.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var courseLower = filter.Course.Trim().ToLower();
            courseQuery = courseQuery.Where(c => c.CourseName.ToLower() == courseLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var statusLower = filter.Status.Trim().ToLower();
            courseQuery = courseQuery.Where(c => c.Status.ToLower() == statusLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            courseQuery = courseQuery.Where(c =>
                c.CourseName.ToLower().Contains(search) ||
                c.CourseCode.ToLower().Contains(search) ||
                c.Duration.ToLower().Contains(search));
        }

        var courses = await courseQuery.OrderBy(c => c.CourseName).ToListAsync();
        var students = await _context.Students.AsNoTracking().ToListAsync();
        var fees = await _context.StudentFees.AsNoTracking().ToListAsync();

        var studentFeeByStudentId = fees
            .GroupBy(f => f.StudentId)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Total = g.Sum(x => x.TotalFees),
                    Paid = g.Sum(x => x.PaidFees),
                    Pending = g.Sum(x => Math.Max(0, x.TotalFees - x.PaidFees))
                });

        var rows = courses.Select(c =>
        {
            var enrolled = students
                .Where(s => s.Course.Equals(c.CourseName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            decimal billed = 0;
            decimal collected = 0;
            decimal pending = 0;
            foreach (var st in enrolled)
            {
                if (studentFeeByStudentId.TryGetValue(st.Id, out var feeInfo))
                {
                    billed += feeInfo.Total;
                    collected += feeInfo.Paid;
                    pending += feeInfo.Pending;
                }
            }

            return new CourseReportRowDto
            {
                CourseId = c.CourseId,
                CourseName = c.CourseName,
                CourseCode = c.CourseCode,
                Duration = c.Duration,
                CourseFees = c.CourseFees,
                Status = c.Status,
                EnrolledStudents = enrolled.Count,
                TotalBilledFees = billed,
                TotalCollectedFees = collected,
                TotalPendingFees = pending
            };
        }).ToList();

        var paged = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new CourseReportResponseDto
        {
            Summary = new CourseReportSummaryDto
            {
                TotalCourses = courses.Count,
                ActiveCourses = courses.Count(c => c.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)),
                InactiveCourses = courses.Count(c => !c.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)),
                TotalFeeStructureSum = courses.Sum(c => c.CourseFees)
            },
            Data = new PagedReportResult<CourseReportRowDto>
            {
                Items = paged,
                TotalCount = rows.Count,
                Page = page,
                PageSize = pageSize
            }
        };
    }

    public async Task<GovtUpdatesReportResponseDto> GetGovernmentUpdatesReportAsync(ReportFilterDto filter)
    {
        var (page, pageSize) = NormalizePagination(filter);
        var query = _context.GovernmentUpdates.AsNoTracking().AsQueryable();

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(u => (u.PublishedAt ?? u.CreatedAt) >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(u => (u.PublishedAt ?? u.CreatedAt) < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category) &&
            !filter.Category.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var catLower = filter.Category.Trim().ToLower();
            query = query.Where(u => u.Category.ToLower() == catLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var statusLower = filter.Status.Trim().ToLower();
            if (statusLower == "published")
                query = query.Where(u => u.IsPublished);
            else if (statusLower == "draft")
                query = query.Where(u => !u.IsPublished);
            else if (statusLower == "important")
                query = query.Where(u => u.IsImportant);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(u =>
                u.Title.ToLower().Contains(search) ||
                u.Category.ToLower().Contains(search) ||
                u.CreatedBy.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync();
        var publishedCount = await query.CountAsync(u => u.IsPublished);
        var importantCount = await query.CountAsync(u => u.IsImportant);

        var categoryBreakdown = await query
            .GroupBy(u => u.Category)
            .Select(g => new CategoryUpdateCountDto
            {
                Category = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(c => c.Count)
            .ToListAsync();

        var items = await query
            .OrderByDescending(u => u.PublishedAt ?? u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new GovtUpdateReportRowDto
            {
                Id = u.Id,
                Title = u.Title,
                Category = u.Category,
                IsImportant = u.IsImportant,
                IsPublished = u.IsPublished,
                PublishedAt = u.PublishedAt,
                ApplicationLastDate = u.ApplicationLastDate,
                CreatedAt = u.CreatedAt,
                CreatedBy = u.CreatedBy
            })
            .ToListAsync();

        return new GovtUpdatesReportResponseDto
        {
            Summary = new GovtUpdatesReportSummaryDto
            {
                TotalUpdates = totalCount,
                PublishedUpdates = publishedCount,
                DraftUpdates = totalCount - publishedCount,
                ImportantUpdates = importantCount,
                CategoryBreakdown = categoryBreakdown
            },
            Data = new PagedReportResult<GovtUpdateReportRowDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            }
        };
    }
}

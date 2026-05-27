using AutoTransport.Application.Interfaces;
using AutoTransport.Domain.Enums;
using AutoTransport.Application.DTOs;
using AutoTransport.Web.Middleware;
using Microsoft.AspNetCore.Mvc;

namespace AutoTransport.Web.Controllers;

[RequireAuth]
public class DashboardController : Controller
{
    private readonly ILeadRepository _leadRepo;
    private readonly IOrderRepository _orderRepo;
    private readonly IDispatchRepository _dispatchRepo;
    private readonly ICarrierRepository _carrierRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ITenantContext _tenant;

    public DashboardController(ILeadRepository leadRepo, IOrderRepository orderRepo,
        IDispatchRepository dispatchRepo, ICarrierRepository carrierRepo,
        IAuditLogRepository auditRepo, ITenantContext tenant)
    {
        _leadRepo = leadRepo; _orderRepo = orderRepo;
        _dispatchRepo = dispatchRepo; _carrierRepo = carrierRepo;
        _auditRepo = auditRepo; _tenant = tenant;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var leads = (await _leadRepo.GetAllAsync(ct)).ToList();
        var orders = (await _orderRepo.GetAllAsync(ct)).ToList();
        var dispatches = (await _dispatchRepo.GetAllAsync(ct)).ToList();
        var carriers = (await _carrierRepo.GetAllAsync(ct)).ToList();
        var recentActivity = (await _auditRepo.GetRecentAsync(10, ct)).ToList();

        var last6Months = Enumerable.Range(0, 6)
            .Select(i => now.AddMonths(-i))
            .Select(d => new MonthlyRevenueDto(
                d.ToString("MMM yyyy"),
                orders.Where(o => o.Status == OrderStatus.Delivered
                    && o.CreatedAt.Year == d.Year && o.CreatedAt.Month == d.Month)
                    .Sum(o => o.QuotedPrice)))
            .Reverse()
            .ToList();

        var stats = new DashboardStatsDto(
            TotalLeads: leads.Count,
            NewLeadsToday: leads.Count(l => l.CreatedAt.Date == now.Date),
            TotalOrders: orders.Count,
            ActiveOrders: orders.Count(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled),
            TotalDispatches: dispatches.Count,
            InTransitDispatches: dispatches.Count(d => d.Status == DispatchStatus.PickedUp || d.Status == DispatchStatus.InTransit),
            TotalCarriers: carriers.Count(c => c.IsActive),
            RevenueThisMonth: orders.Where(o => o.Status == OrderStatus.Delivered && o.CreatedAt.Year == now.Year && o.CreatedAt.Month == now.Month).Sum(o => o.QuotedPrice),
            RevenueAllTime: orders.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.QuotedPrice),
            MonthlyRevenue: last6Months,
            LeadsByStatus: Enum.GetValues<LeadStatus>()
                .Select(s => new LeadStatusCountDto(s.ToString(), leads.Count(l => l.Status == s)))
                .ToList(),
            RecentActivity: recentActivity.Select(a => new RecentActivityDto(a.Action, a.EntityName, a.UserName, a.CreatedAt)).ToList()
        );

        return View(stats);
    }
}

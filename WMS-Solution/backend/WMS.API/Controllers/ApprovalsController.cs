using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Enums;

namespace WMS.API.Controllers;

public class ApprovalsController : ApiControllerBase
{
    private readonly IApprovalService _approvals;
    public ApprovalsController(IApprovalService approvals) => _approvals = approvals;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ApprovalStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
        => Ok(await _approvals.ListAsync(status, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _approvals.GetAsync(id, ct));

    [HttpPost("issue-request")]
    public async Task<IActionResult> CreateIssue([FromBody] CreateIssueApprovalRequest request, CancellationToken ct)
        => FromResult(await _approvals.CreateIssueRequestAsync(request, ct));

    [HttpPost("asset-assignment-request")]
    public async Task<IActionResult> CreateAssetAssignment([FromBody] CreateAssetAssignmentApprovalRequest request, CancellationToken ct)
        => FromResult(await _approvals.CreateAssetAssignmentRequestAsync(request, ct));

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Approver}")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ApprovalDecisionRequest request, CancellationToken ct)
        => FromResult(await _approvals.ApproveAsync(id, request, ct));

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Approver}")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] ApprovalDecisionRequest request, CancellationToken ct)
        => FromResult(await _approvals.RejectAsync(id, request, ct));
}

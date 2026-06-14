using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;

namespace WMS.API.Controllers;

[Route("api/org")]
public class OrganizationController : ApiControllerBase
{
    private readonly IOrganizationService _org;
    public OrganizationController(IOrganizationService org) => _org = org;

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct) => Ok(await _org.GetDashboardAsync(ct));

    [HttpGet("buildings")]
    public async Task<IActionResult> Buildings(CancellationToken ct) => Ok(await _org.ListBuildingsAsync(ct));

    [HttpPost("buildings")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateBuilding([FromBody] CreateBuildingRequest r, CancellationToken ct)
        => FromResult(await _org.CreateBuildingAsync(r, ct));

    [HttpGet("departments")]
    public async Task<IActionResult> Departments(CancellationToken ct) => Ok(await _org.ListDepartmentsAsync(ct));

    [HttpPost("departments")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentRequest r, CancellationToken ct)
        => FromResult(await _org.CreateDepartmentAsync(r, ct));

    [HttpGet("sections")]
    public async Task<IActionResult> Sections(CancellationToken ct) => Ok(await _org.ListSectionsAsync(ct));

    [HttpPost("sections")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateSection([FromBody] CreateSectionRequest r, CancellationToken ct)
        => FromResult(await _org.CreateSectionAsync(r, ct));

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses(CancellationToken ct) => Ok(await _org.ListWarehousesAsync(ct));

    [HttpPost("warehouses")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateWarehouse([FromBody] CreateWarehouseRequest r, CancellationToken ct)
        => FromResult(await _org.CreateWarehouseAsync(r, ct));

    [HttpGet("employees")]
    public async Task<IActionResult> Employees(CancellationToken ct) => Ok(await _org.ListEmployeesAsync(ct));

    [HttpPost("employees")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeRequest r, CancellationToken ct)
        => FromResult(await _org.CreateEmployeeAsync(r, ct));
}

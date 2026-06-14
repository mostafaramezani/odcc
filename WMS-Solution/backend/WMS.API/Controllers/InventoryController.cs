using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;

namespace WMS.API.Controllers;

public class InventoryController : ApiControllerBase
{
    private readonly IInventoryService _inventory;
    public InventoryController(IInventoryService inventory) => _inventory = inventory;

    [HttpPost("receive")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Receive([FromBody] ReceiveStockRequest request, CancellationToken ct)
        => FromResult(await _inventory.ReceiveAsync(request, ct));

    [HttpPost("issue")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Issue([FromBody] IssueStockRequest request, CancellationToken ct)
        => FromResult(await _inventory.IssueAsync(request, ct));

    [HttpPost("transfer")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Transfer([FromBody] TransferStockRequest request, CancellationToken ct)
        => FromResult(await _inventory.TransferAsync(request, ct));

    [HttpPost("adjust")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Adjust([FromBody] AdjustStockRequest request, CancellationToken ct)
        => FromResult(await _inventory.AdjustAsync(request, ct));

    [HttpGet("stock-levels")]
    public async Task<IActionResult> StockLevels([FromQuery] Guid? warehouseId, CancellationToken ct)
        => Ok(await _inventory.GetStockLevelsAsync(warehouseId, ct));

    [HttpGet("low-stock")]
    public async Task<IActionResult> LowStock(CancellationToken ct)
        => Ok(await _inventory.GetLowStockAlertsAsync(ct));

    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions([FromQuery] Guid? itemId, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
        => Ok(await _inventory.GetTransactionsAsync(itemId, page, pageSize, ct));
}

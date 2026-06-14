using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;

namespace WMS.API.Controllers;

public class ItemsController : ApiControllerBase
{
    private readonly IItemService _items;
    private readonly IBarcodeService _barcode;
    public ItemsController(IItemService items, IBarcodeService barcode) { _items = items; _barcode = barcode; }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
        => Ok(await _items.ListAsync(search, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _items.GetAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Create([FromBody] CreateItemRequest request, CancellationToken ct)
        => FromResult(await _items.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateItemRequest request, CancellationToken ct)
        => FromResult(await _items.UpdateAsync(id, request, ct));

    /// <summary>Returns a PNG QR code (base64 data URI) for the item.</summary>
    [HttpGet("{id:guid}/qrcode")]
    public async Task<IActionResult> QrCode(Guid id, CancellationToken ct)
    {
        var item = await _items.GetAsync(id, ct);
        if (!item.Succeeded) return BadRequest(new { error = item.Error });
        var payload = item.Data!.QrCodePayload ?? $"WMS:ITEM:{id}";
        return Ok(new { payload, dataUri = _barcode.GenerateQrPngBase64(payload) });
    }
}

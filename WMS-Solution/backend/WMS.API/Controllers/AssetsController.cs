using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Enums;

namespace WMS.API.Controllers;

public class AssetsController : ApiControllerBase
{
    private readonly IAssetService _assets;
    private readonly IBarcodeService _barcode;
    public AssetsController(IAssetService assets, IBarcodeService barcode) { _assets = assets; _barcode = barcode; }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] AssetLifecycleState? state,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
        => Ok(await _assets.ListAsync(search, state, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _assets.GetAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Create([FromBody] CreateAssetRequest request, CancellationToken ct)
        => FromResult(await _assets.CreateAsync(request, ct));

    [HttpPost("assign")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Assign([FromBody] AssignAssetRequest request, CancellationToken ct)
        => FromResult(await _assets.AssignAsync(request, ct));

    [HttpPost("return")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Operator}")]
    public async Task<IActionResult> Return([FromBody] ReturnAssetRequest request, CancellationToken ct)
        => FromResult(await _assets.ReturnAsync(request, ct));

    [HttpPost("change-state")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> ChangeState([FromBody] ChangeAssetStateRequest request, CancellationToken ct)
        => FromResult(await _assets.ChangeStateAsync(request, ct));

    [HttpGet("{id:guid}/qrcode")]
    public async Task<IActionResult> QrCode(Guid id, CancellationToken ct)
    {
        var asset = await _assets.GetAsync(id, ct);
        if (!asset.Succeeded) return BadRequest(new { error = asset.Error });
        var payload = asset.Data!.QrCodePayload;
        return Ok(new { payload, dataUri = _barcode.GenerateQrPngBase64(payload) });
    }
}

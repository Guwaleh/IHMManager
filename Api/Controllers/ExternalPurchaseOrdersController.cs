using Api.Contracts.Events;
using Api.DTOs;
using Api.Filters;
using Api.Services;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.External
{
    [Route("api/v1/purchase-orders")]
    [ApiController]
    public class ExternalPurchaseOrdersController : ControllerBase
    {
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ApiKeyService _apiKeyService;

        public ExternalPurchaseOrdersController(IPublishEndpoint publishEndpoint, ApiKeyService apiKeyService)
        {
            _publishEndpoint = publishEndpoint;
            _apiKeyService = apiKeyService;
        }

        // ----------------------------------------------------------------
        // M2M Integration endpoint — protected by API key (X-Api-Key header)
        // ----------------------------------------------------------------

        [HttpPost]
        [ServiceFilter(typeof(ApiKeyAuthFilter))]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> ReceivePurchaseOrder([FromBody] PurchaseOrderDto incomingPo)
        {
            var poEvent = new PurchaseOrderReceived
            {
                PoNumber = incomingPo.PoNumber,
                ImoNo = incomingPo.ImoNo,
                SupplierName = incomingPo.SupplierName,
                Items = incomingPo.Items.Select(i => new PoItemMessage
                {
                    Description = i.Description,
                    Quantity = i.Quantity
                }).ToList()
            };

            await _publishEndpoint.Publish(poEvent);

            return Accepted(new
            {
                Message = "Purchase Order received and queued for processing.",
                PoNumber = incomingPo.PoNumber
            });
        }

        // ----------------------------------------------------------------
        // API key management — protected by Zitadel JWT (human admin auth)
        // ----------------------------------------------------------------

        /// <summary>
        /// Generate a new API key for an ERP integration client.
        /// The raw key is returned exactly once and cannot be recovered.
        /// </summary>
        [HttpPost("keys")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GenerateApiKey([FromBody] GenerateApiKeyRequest request)
        {
            var rawKey = await _apiKeyService.CreateAsync(
                request.ClientName,
                request.CompanyId,
                request.ExpiresAt);

            return Ok(new
            {
                RawKey = rawKey,
                ClientName = request.ClientName,
                Warning = "Store this key securely. It will not be shown again."
            });
        }

        /// <summary>
        /// List all API keys (hashes and metadata only — never the raw keys).
        /// </summary>
        [HttpGet("keys")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ListApiKeys()
        {
            var keys = await _apiKeyService.ListAsync();
            return Ok(keys);
        }

        /// <summary>
        /// Revoke an API key. The key is immediately deactivated.
        /// </summary>
        [HttpDelete("keys/{id:int}")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RevokeApiKey(int id)
        {
            var revoked = await _apiKeyService.RevokeAsync(id);
            return revoked ? NoContent() : NotFound();
        }
    }
}

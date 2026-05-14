using BankApp.api.Application.Services;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace BankApp.api.Controllers
{
    [ApiController]
    [Route("api/v1/accounts")]
    public class AccountsController : ControllerBase
    {
        private readonly TransferService _transferService;

        public AccountsController(TransferService transferService)
        {
            _transferService = transferService;
        }

        [HttpGet("{id}/limits")]
        public async Task<IActionResult> GetLimits(string id, [FromQuery] string currency)
        {
            try
            {
                var remaining = await _transferService.GetRemainingDailyLimitAsync(id, currency);
                var used = await _transferService.GetUsedTodayAsync(id, currency);
                return Ok(new { accountId = id, currency = currency.Trim().ToUpperInvariant(), used, remaining });
            }
            catch (ArgumentException ex)
            {
                return ValidationProblem(detail: ex.Message);
            }
        }
    }
}

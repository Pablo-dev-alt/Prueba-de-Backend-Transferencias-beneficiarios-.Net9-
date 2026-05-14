using BankApp.api.Application.DTOs;
using BankApp.api.Application.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace BankApp.api.Controllers
{
    [ApiController]
    [Route("api/v1/transfers")]
    public class TransfersController : ControllerBase
    {
        private readonly TransferService _service;

        public TransfersController(TransferService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TransferCreateDto dto)
        {
            try
            {
                var t = await _service.CreateAsync(dto);
                return Ok(t); // idempotency returns 200 with existing or new
            }
            catch (ArgumentException ex)
            {
                return ValidationProblem(detail: ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { detail = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Problem(detail: ex.Message, statusCode: 400);
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var t = await _service.GetByIdAsync(id);
            if (t == null) return NotFound();
            return Ok(t);
        }

        [HttpGet]
        public async Task<IActionResult> GetList([FromQuery] string customerId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            try
            {
                var (items, total) = await _service.GetByFilterAsync(customerId, from, to, status, page, pageSize);
                Response.Headers["X-Total-Count"] = total.ToString();
                var meta = new { page, pageSize, total };
                return Ok(new { items, meta });
            }
            catch (ArgumentException ex)
            {
                return ValidationProblem(detail: ex.Message);
            }
        }
    }
}

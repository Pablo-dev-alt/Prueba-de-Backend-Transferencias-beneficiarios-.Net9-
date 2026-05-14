using BankApp.api.Application.DTOs;
using BankApp.api.Application.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace BankApp.api.Controllers
{
    [ApiController]
    [Route("api/v1/beneficiaries")]
    public class BeneficiariesController : ControllerBase
    {
        private readonly BeneficiaryService _service;

        public BeneficiariesController(BeneficiaryService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] BeneficiaryCreateDto dto)
        {
            try
            {
                var ben = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = ben.Id }, ben);
            }
            catch (ArgumentException ex)
            {
                return ValidationProblem(detail: ex.Message);
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var ben = await _service.GetByIdAsync(id);
            if (ben == null) return NotFound();
            return Ok(ben);
        }

        [HttpGet]
        public async Task<IActionResult> GetByCustomer([FromQuery] string customerId)
        {
            var list = await _service.GetByCustomerAsync(customerId);
            return Ok(list);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] BeneficiaryUpdateDto dto)
        {
            try
            {
                await _service.UpdateAsync(id, dto);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (ArgumentException ex)
            {
                return ValidationProblem(detail: ex.Message);
            }
            catch (Application.Exceptions.ConcurrencyException ex)
            {
                return Conflict(new { detail = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _service.SoftDeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }
    }
}

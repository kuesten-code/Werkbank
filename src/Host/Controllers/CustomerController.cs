using Microsoft.AspNetCore.Mvc;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Shared.Contracts.Host;
using Kuestencode.Werkbank.Host.Auth;
using Kuestencode.Werkbank.Host.Models;

namespace Kuestencode.Werkbank.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[RequireRole(UserRole.Admin, UserRole.Buero, UserRole.Mitarbeiter)]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerDto>>> GetAll()
    {
        var customers = await _customerService.GetAllAsync();
        return Ok(customers.Select(MapToDto).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id)
    {
        var customer = await _customerService.GetByIdAsync(id);
        if (customer == null) return NotFound();
        return Ok(MapToDto(customer));
    }

    [HttpGet("generate-number")]
    public async Task<ActionResult<string>> GenerateNumber()
    {
        var number = await _customerService.GenerateCustomerNumberAsync();
        return Ok(number);
    }

    [HttpPost]
    [RequireRole(UserRole.Admin, UserRole.Buero)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CreateCustomerRequest request)
    {
        var customer = new Customer
        {
            CustomerNumber = request.CustomerNumber,
            Name = request.Name,
            Address = request.Address,
            PostalCode = request.PostalCode,
            City = request.City,
            Country = request.Country,
            Email = request.Email,
            Phone = request.Phone,
            Notes = request.Notes,
            Salutation = request.Salutation,
            DocumentLanguage = ParseLanguage(request.DocumentLanguage)
        };

        var created = await _customerService.CreateAsync(customer);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, MapToDto(created));
    }

    [HttpPut("{id}")]
    [RequireRole(UserRole.Admin, UserRole.Buero)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerRequest request)
    {
        var customer = await _customerService.GetByIdAsync(id);
        if (customer == null) return NotFound();

        customer.CustomerNumber = request.CustomerNumber;
        customer.Name = request.Name;
        customer.Address = request.Address;
        customer.PostalCode = request.PostalCode;
        customer.City = request.City;
        customer.Country = request.Country;
        customer.Email = request.Email;
        customer.Phone = request.Phone;
        customer.Notes = request.Notes;
        customer.Salutation = request.Salutation;
        customer.DocumentLanguage = ParseLanguage(request.DocumentLanguage);

        await _customerService.UpdateAsync(customer);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [RequireRole(UserRole.Admin, UserRole.Buero)]
    public async Task<IActionResult> Delete(int id)
    {
        await _customerService.DeleteAsync(id);
        return NoContent();
    }

    private CustomerDto MapToDto(Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            CustomerNumber = customer.CustomerNumber,
            Name = customer.Name,
            Address = customer.Address,
            PostalCode = customer.PostalCode,
            City = customer.City,
            Country = customer.Country,
            Email = customer.Email,
            Phone = customer.Phone,
            Notes = customer.Notes,
            Salutation = customer.Salutation,
            DocumentLanguage = customer.DocumentLanguage.ToString()
        };
    }

    private static DocumentLanguage ParseLanguage(string value) =>
        Enum.TryParse<DocumentLanguage>(value, out var language) ? language : DocumentLanguage.German;
}

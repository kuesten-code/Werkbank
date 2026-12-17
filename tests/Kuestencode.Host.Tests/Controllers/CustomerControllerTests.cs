using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Shared.Contracts.Host;
using Kuestencode.Werkbank.Host.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Kuestencode.Host.Tests.Controllers;

public class CustomerControllerTests
{
    private readonly Mock<ICustomerService> _customers = new();
    private readonly CustomerController _controller;

    public CustomerControllerTests()
    {
        _controller = new CustomerController(_customers.Object);
    }

    [Fact]
    public async Task GetById_LiefertBelegspracheAlsName()
    {
        _customers.Setup(c => c.GetByIdAsync(3)).ReturnsAsync(new Customer { Id = 3, Name = "Acme Ltd", DocumentLanguage = DocumentLanguage.English });

        var result = await _controller.GetById(3);

        result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<CustomerDto>()
            .Which.DocumentLanguage.Should().Be("English");
    }

    [Theory]
    [InlineData("English", DocumentLanguage.English)]
    [InlineData("unbekannt", DocumentLanguage.German)]
    public async Task Create_UebernimmtBelegsprache(string language, DocumentLanguage expected)
    {
        Customer? created = null;
        _customers.Setup(c => c.CreateAsync(It.IsAny<Customer>()))
            .Callback<Customer>(c => created = c)
            .ReturnsAsync((Customer c) => c);

        await _controller.Create(new CreateCustomerRequest { Name = "Acme Ltd", DocumentLanguage = language });

        created!.DocumentLanguage.Should().Be(expected);
    }

    [Fact]
    public async Task Update_AendertBelegsprache()
    {
        var customer = new Customer { Id = 3, Name = "Acme Ltd", DocumentLanguage = DocumentLanguage.German };
        _customers.Setup(c => c.GetByIdAsync(3)).ReturnsAsync(customer);

        var result = await _controller.Update(3, new UpdateCustomerRequest { Name = "Acme Ltd", DocumentLanguage = "English" });

        result.Should().BeOfType<NoContentResult>();
        customer.DocumentLanguage.Should().Be(DocumentLanguage.English);
        _customers.Verify(c => c.UpdateAsync(customer));
    }
}

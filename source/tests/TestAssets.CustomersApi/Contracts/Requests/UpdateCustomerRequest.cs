using Microsoft.AspNetCore.Mvc;
using System;

namespace TestAssets.CustomersApi.Contracts.Requests;

public class UpdateCustomerRequest
{
    [FromRoute(Name = "id")] public Guid? Id { get; init; }

    [FromBody] public CustomerRequest Customer { get; set; } = default!;
}

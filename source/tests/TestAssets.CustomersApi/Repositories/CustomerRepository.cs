using System.Collections.Concurrent;
using TestAssets.CustomersApi.Contracts.Data;

namespace TestAssets.CustomersApi.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private static readonly ConcurrentDictionary<Guid, CustomerDto> _customers = new();

    static CustomerRepository()
    {
        // Initialize with 20 sample customers
        CustomerDto[] sampleCustomers = new[]
        {
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "alice_dev", FullName = "Alice Johnson", Email = "alice.johnson@example.com", DateOfBirth = new DateTime(1990, 3, 15, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "bob_coder", FullName = "Bob Smith", Email = "bob.smith@example.com", DateOfBirth = new DateTime(1985, 7, 22, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "charlie_tech", FullName = "Charlie Brown", Email = "charlie.brown@example.com", DateOfBirth = new DateTime(1992, 11, 8, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "diana_prog", FullName = "Diana Martinez", Email = "diana.martinez@example.com", DateOfBirth = new DateTime(1988, 5, 30, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "ethan_code", FullName = "Ethan Davis", Email = "ethan.davis@example.com", DateOfBirth = new DateTime(1995, 1, 12, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "fiona_dev", FullName = "Fiona Wilson", Email = "fiona.wilson@example.com", DateOfBirth = new DateTime(1991, 9, 25, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "george_tech", FullName = "George Taylor", Email = "george.taylor@example.com", DateOfBirth = new DateTime(1987, 4, 18, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "hannah_prog", FullName = "Hannah Anderson", Email = "hannah.anderson@example.com", DateOfBirth = new DateTime(1993, 12, 3, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "ian_coder", FullName = "Ian Thompson", Email = "ian.thompson@example.com", DateOfBirth = new DateTime(1989, 6, 14, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "julia_dev", FullName = "Julia Garcia", Email = "julia.garcia@example.com", DateOfBirth = new DateTime(1994, 2, 28, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "kevin_tech", FullName = "Kevin Rodriguez", Email = "kevin.rodriguez@example.com", DateOfBirth = new DateTime(1986, 10, 7, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "laura_prog", FullName = "Laura Lopez", Email = "laura.lopez@example.com", DateOfBirth = new DateTime(1990, 8, 19, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "mike_code", FullName = "Michael Lee", Email = "michael.lee@example.com", DateOfBirth = new DateTime(1992, 4, 11, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "nina_dev", FullName = "Nina Patel", Email = "nina.patel@example.com", DateOfBirth = new DateTime(1991, 12, 24, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "oscar_tech", FullName = "Oscar Hernandez", Email = "oscar.hernandez@example.com", DateOfBirth = new DateTime(1988, 3, 5, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "paula_prog", FullName = "Paula White", Email = "paula.white@example.com", DateOfBirth = new DateTime(1993, 7, 16, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "quinn_coder", FullName = "Quinn Jackson", Email = "quinn.jackson@example.com", DateOfBirth = new DateTime(1987, 11, 29, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "rachel_dev", FullName = "Rachel Green", Email = "rachel.green@example.com", DateOfBirth = new DateTime(1995, 5, 21, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "sam_tech", FullName = "Samuel Brown", Email = "samuel.brown@example.com", DateOfBirth = new DateTime(1989, 9, 13, 0, 0, 0, DateTimeKind.Utc) },
            new CustomerDto { Id = Guid.NewGuid(), GitHubUsername = "tina_prog", FullName = "Tina Chen", Email = "tina.chen@example.com", DateOfBirth = new DateTime(1994, 1, 7, 0, 0, 0, DateTimeKind.Utc) }
        };

        foreach (CustomerDto customer in sampleCustomers)
        {
            _customers.TryAdd(customer.Id, customer);
        }
    }
    public Task<bool> CreateAsync(CustomerDto customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        if (customer.Id == Guid.Empty)
        {
            throw new ArgumentException("Customer Id cannot be empty.", nameof(customer));
        }

        bool result = _customers.TryAdd(customer.Id, customer);
        return Task.FromResult(result);
    }

    public Task<CustomerDto?> GetAsync(Guid id)
    {
        _customers.TryGetValue(id, out CustomerDto? customer);
        return Task.FromResult(customer);
    }

    public Task<IEnumerable<CustomerDto>> GetAllAsync()
    {
        IEnumerable<CustomerDto> customers = _customers.Values.ToList().AsEnumerable();
        return Task.FromResult(customers);
    }

    public Task<bool> UpdateAsync(CustomerDto customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        if (customer.Id == Guid.Empty)
        {
            throw new ArgumentException("Customer Id cannot be empty.", nameof(customer));
        }

        // Check if customer exists
        if (!_customers.ContainsKey(customer.Id))
        {
            return Task.FromResult(false);
        }

        // Update the customer
        _customers[customer.Id] = customer;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid id)
    {
        bool result = _customers.TryRemove(id, out _);
        return Task.FromResult(result);
    }

    // Optional: Method to clear all data (useful for testing)
    public static void ClearAllData()
    {
        _customers.Clear();
    }

    // Optional: Method to seed data (useful for testing)
    public static void SeedData(IEnumerable<CustomerDto> customers)
    {
        foreach (CustomerDto customer in customers)
        {
            _customers.TryAdd(customer.Id, customer);
        }
    }
}

namespace Tests.Component.RoslynAnalyzer.Accuracy;

/// <summary>
/// Static analyzer for TestAssets.CustomersApi that pre-computes expected MCP results
/// Based on known architectural patterns and code structure
/// </summary>
public sealed class CustomersApiStaticAnalyzer
{
    
    /// <summary>
    /// Generate comprehensive accuracy test scenarios for all important symbols in CustomersApi
    /// </summary>
    public AccuracyTestScenario[] GenerateAllTestScenarios()
    {
        var scenarios = new List<AccuracyTestScenario>();
        
        // Core entity tests
        scenarios.AddRange(GenerateCustomerEntityScenarios());
        
        // Interface implementation tests
        scenarios.AddRange(GenerateInterfaceImplementationScenarios());
        
        // Controller tests
        scenarios.AddRange(GenerateControllerScenarios());
        
        // Service layer tests
        scenarios.AddRange(GenerateServiceLayerScenarios());
        
        // Value object tests
        scenarios.AddRange(GenerateValueObjectScenarios());
        
        // Extension method tests
        scenarios.AddRange(GenerateExtensionMethodScenarios());
        
        return scenarios.ToArray();
    }
    
    public AccuracyTestScenario[] GenerateCustomerEntityScenarios()
    {
        return new[]
        {
            new AccuracyTestScenario(
                "Customer",
                "Core Customer entity - should find all usages across layers",
                new ExpectedMcpResults(
                    FindReferences: new ExpectedFindReferencesResult(
                        TotalCount: 15, // Estimated: constructors, properties, methods, mappers
                        References: new[]
                        {
                            new ExpectedReference("CustomerController.cs", 25, 33, "request.ToCustomer()", "Call"),
                            new ExpectedReference("CustomerController.cs", 37, 9, "Customer? customer", "Declaration"),
                            new ExpectedReference("CustomerController.cs", 51, 35, "IEnumerable<Customer>", "Declaration"),
                            new ExpectedReference("CustomerService.cs", 22, 37, "Task<bool> CreateAsync(Customer", "Parameter"),
                            new ExpectedReference("CustomerService.cs", 42, 24, "Task<Customer?>", "ReturnType"),
                            // Add more expected references...
                        }
                    ),
                    GetTypeHierarchy: new ExpectedGetTypeHierarchyResult(
                        Type: new ExpectedTypeInfo("Customer", "Class", "Customer.cs", 5, "TestAssets.CustomersApi.Domain.Customer"),
                        BaseTypes: Array.Empty<ExpectedTypeInfo>(), // No inheritance
                        DerivedTypes: Array.Empty<ExpectedTypeInfo>(), // No derived classes
                        Interfaces: Array.Empty<ExpectedTypeInfo>() // No interfaces implemented
                    ),
                    AnalyzeDependencies: new ExpectedAnalyzeDependenciesResult(
                        Target: "Customer",
                        TargetType: "Class",
                        Dependencies: new[]
                        {
                            new ExpectedDependencyInfo("CustomerId", "Class", "CustomerId.cs", 1, "TestAssets.CustomersApi.Domain.Common.CustomerId"),
                            new ExpectedDependencyInfo("GitHubUsername", "Class", "GitHubUsername.cs", 1, "TestAssets.CustomersApi.Domain.Common.GitHubUsername"),
                            new ExpectedDependencyInfo("FullName", "Class", "FullName.cs", 1, "TestAssets.CustomersApi.Domain.Common.FullName"),
                            new ExpectedDependencyInfo("Email", "Class", "Email.cs", 1, "TestAssets.CustomersApi.Domain.Common.Email"),
                            new ExpectedDependencyInfo("DateOfBirth", "Class", "DateOfBirth.cs", 1, "TestAssets.CustomersApi.Domain.Common.DateOfBirth")
                        },
                        Dependents: new[]
                        {
                            new ExpectedDependencyInfo("CustomerService", "Class", "CustomerService.cs", 1, "TestAssets.CustomersApi.Services.CustomerService"),
                            new ExpectedDependencyInfo("ApiContractToDomainMapper", "Class", "ApiContractToDomainMapper.cs", 1, "TestAssets.CustomersApi.Mapping.ApiContractToDomainMapper"),
                            new ExpectedDependencyInfo("DomainToApiContractMapper", "Class", "DomainToApiContractMapper.cs", 1, "TestAssets.CustomersApi.Mapping.DomainToApiContractMapper"),
                            new ExpectedDependencyInfo("DomainToDtoMapper", "Class", "DomainToDtoMapper.cs", 1, "TestAssets.CustomersApi.Mapping.DomainToDtoMapper")
                        }
                    )
                )
            )
        };
    }
    
    public AccuracyTestScenario[] GenerateInterfaceImplementationScenarios()
    {
        return new[]
        {
            new AccuracyTestScenario(
                "ICustomerService",
                "Interface with single implementation - should find CustomerService",
                new ExpectedMcpResults(
                    FindReferences: new ExpectedFindReferencesResult(
                        TotalCount: 3, // Interface declaration, implementation, constructor injection
                        References: new[]
                        {
                            new ExpectedReference("ICustomerService.cs", 5, 18, "public interface ICustomerService", "Declaration"),
                            new ExpectedReference("CustomerService.cs", 11, 14, "class CustomerService : ICustomerService", "Implementation"),
                            new ExpectedReference("CustomerController.cs", 15, 31, "ICustomerService _customerService", "Field")
                        }
                    ),
                    GetTypeHierarchy: new ExpectedGetTypeHierarchyResult(
                        Type: new ExpectedTypeInfo("ICustomerService", "Interface", "ICustomerService.cs", 5, "TestAssets.CustomersApi.Services.ICustomerService"),
                        BaseTypes: Array.Empty<ExpectedTypeInfo>(),
                        DerivedTypes: new[]
                        {
                            new ExpectedTypeInfo("CustomerService", "Class", "CustomerService.cs", 11, "TestAssets.CustomersApi.Services.CustomerService")
                        },
                        Interfaces: Array.Empty<ExpectedTypeInfo>()
                    ),
                    FindImplementations: new ExpectedFindImplementationsResult(
                        Interface: new ExpectedInterfaceInfo("ICustomerService", "Interface", "ICustomerService.cs", 5, "TestAssets.CustomersApi.Services.ICustomerService"),
                        Implementations: new[]
                        {
                            new ExpectedImplementationInfo("CustomerService", "Class", "CustomerService.cs", 11, "TestAssets.CustomersApi.Services.CustomerService")
                        },
                        TotalCount: 1
                    )
                )
            ),
            
            new AccuracyTestScenario(
                "IGitHubService",
                "Interface with single implementation - should find GitHubService",
                new ExpectedMcpResults(
                    FindReferences: new ExpectedFindReferencesResult(
                        TotalCount: 3,
                        References: new[]
                        {
                            new ExpectedReference("IGitHubService.cs", 3, 18, "public interface IGitHubService", "Declaration"),
                            new ExpectedReference("GitHubService.cs", 6, 14, "class GitHubService : IGitHubService", "Implementation"),
                            new ExpectedReference("CustomerService.cs", 14, 27, "IGitHubService _gitHubService", "Field")
                        }
                    ),
                    FindImplementations: new ExpectedFindImplementationsResult(
                        Interface: new ExpectedInterfaceInfo("IGitHubService", "Interface", "IGitHubService.cs", 3, "TestAssets.CustomersApi.Services.IGitHubService"),
                        Implementations: new[]
                        {
                            new ExpectedImplementationInfo("GitHubService", "Class", "GitHubService.cs", 6, "TestAssets.CustomersApi.Services.GitHubService")
                        },
                        TotalCount: 1
                    )
                )
            )
        };
    }
    
    public AccuracyTestScenario[] GenerateControllerScenarios()
    {
        return new[]
        {
            new AccuracyTestScenario(
                "CustomerController",
                "Main API controller - should show method calls to service layer",
                new ExpectedMcpResults(
                    GetCallGraph: new ExpectedGetCallGraphResult(
                        Method: new ExpectedMethodInfo("Create", "CustomerController", "CustomerController.cs", 23, "TestAssets.CustomersApi.Controllers.CustomerController.Create"),
                        Callers: Array.Empty<ExpectedMethodInfo>(), // Entry point
                        Callees: new[]
                        {
                            new ExpectedMethodInfo("ToCustomer", "ApiContractToDomainMapper", "ApiContractToDomainMapper.cs", 9, "TestAssets.CustomersApi.Mapping.ApiContractToDomainMapper.ToCustomer"),
                            new ExpectedMethodInfo("CreateAsync", "CustomerService", "CustomerService.cs", 22, "TestAssets.CustomersApi.Services.CustomerService.CreateAsync"),
                            new ExpectedMethodInfo("ToCustomerResponse", "DomainToApiContractMapper", "DomainToApiContractMapper.cs", 8, "TestAssets.CustomersApi.Mapping.DomainToApiContractMapper.ToCustomerResponse")
                        }
                    ),
                    AnalyzeDependencies: new ExpectedAnalyzeDependenciesResult(
                        Target: "CustomerController",
                        TargetType: "Class",
                        Dependencies: new[]
                        {
                            new ExpectedDependencyInfo("ICustomerService", "Interface", "ICustomerService.cs", 1, "TestAssets.CustomersApi.Services.ICustomerService"),
                            new ExpectedDependencyInfo("ControllerBase", "Class", "", 1, "Microsoft.AspNetCore.Mvc.ControllerBase"),
                            new ExpectedDependencyInfo("CustomerRequest", "Class", "CustomerRequest.cs", 1, "TestAssets.CustomersApi.Contracts.Requests.CustomerRequest"),
                            new ExpectedDependencyInfo("UpdateCustomerRequest", "Class", "UpdateCustomerRequest.cs", 1, "TestAssets.CustomersApi.Contracts.Requests.UpdateCustomerRequest")
                        },
                        Dependents: Array.Empty<ExpectedDependencyInfo>() // Top-level controller
                    )
                )
            )
        };
    }
    
    public AccuracyTestScenario[] GenerateServiceLayerScenarios()
    {
        return new[]
        {
            new AccuracyTestScenario(
                "CreateAsync",
                "CustomerService.CreateAsync method - should show complex call graph",
                new ExpectedMcpResults(
                    GetCallGraph: new ExpectedGetCallGraphResult(
                        Method: new ExpectedMethodInfo("CreateAsync", "CustomerService", "CustomerService.cs", 22, "TestAssets.CustomersApi.Services.CustomerService.CreateAsync"),
                        Callers: new[]
                        {
                            new ExpectedMethodInfo("Create", "CustomerController", "CustomerController.cs", 27, "TestAssets.CustomersApi.Controllers.CustomerController.Create")
                        },
                        Callees: new[]
                        {
                            new ExpectedMethodInfo("GetAsync", "CustomerRepository", "CustomerRepository.cs", 55, "TestAssets.CustomersApi.Repositories.CustomerRepository.GetAsync"),
                            new ExpectedMethodInfo("IsValidGitHubUser", "GitHubService", "GitHubService.cs", 13, "TestAssets.CustomersApi.Services.GitHubService.IsValidGitHubUser"),
                            new ExpectedMethodInfo("ToCustomerDto", "DomainToDtoMapper", "DomainToDtoMapper.cs", 8, "TestAssets.CustomersApi.Mapping.DomainToDtoMapper.ToCustomerDto"),
                            new ExpectedMethodInfo("CreateAsync", "CustomerRepository", "CustomerRepository.cs", 42, "TestAssets.CustomersApi.Repositories.CustomerRepository.CreateAsync")
                        }
                    )
                )
            )
        };
    }
    
    public AccuracyTestScenario[] GenerateValueObjectScenarios()
    {
        return new[]
        {
            new AccuracyTestScenario(
                "CustomerId",
                "Value object with ValueOf inheritance - should show inheritance hierarchy",
                new ExpectedMcpResults(
                    GetTypeHierarchy: new ExpectedGetTypeHierarchyResult(
                        Type: new ExpectedTypeInfo("CustomerId", "Class", "CustomerId.cs", 5, "TestAssets.CustomersApi.Domain.Common.CustomerId"),
                        BaseTypes: new[]
                        {
                            new ExpectedTypeInfo("ValueOf", "Class", "", 0, "ValueOf.ValueOf<System.Guid, TestAssets.CustomersApi.Domain.Common.CustomerId>")
                        },
                        DerivedTypes: Array.Empty<ExpectedTypeInfo>(),
                        Interfaces: Array.Empty<ExpectedTypeInfo>()
                    ),
                    FindReferences: new ExpectedFindReferencesResult(
                        TotalCount: 8, // Property in Customer, usages in mappers, etc.
                        References: new[]
                        {
                            new ExpectedReference("Customer.cs", 7, 5, "public CustomerId Id { get; init; }", "Property"),
                            new ExpectedReference("CustomerDto.cs", 5, 17, "public Guid Id { get; set; }", "Property"),
                            // Add more references in mappers, constructors, etc.
                        }
                    )
                )
            ),
            
            new AccuracyTestScenario(
                "Email",
                "Value object with validation - should show validation dependencies",
                new ExpectedMcpResults(
                    AnalyzeDependencies: new ExpectedAnalyzeDependenciesResult(
                        Target: "Email",
                        TargetType: "Class",
                        Dependencies: new[]
                        {
                            new ExpectedDependencyInfo("ValueOf", "Class", "", 1, "ValueOf.ValueOf<System.String, TestAssets.CustomersApi.Domain.Common.Email>"),
                            new ExpectedDependencyInfo("Regex", "Class", "", 1, "System.Text.RegularExpressions.Regex"),
                            new ExpectedDependencyInfo("ValidationException", "Class", "", 1, "FluentValidation.ValidationException")
                        },
                        Dependents: new[]
                        {
                            new ExpectedDependencyInfo("Customer", "Class", "Customer.cs", 1, "TestAssets.CustomersApi.Domain.Customer")
                        }
                    )
                )
            )
        };
    }
    
    public AccuracyTestScenario[] GenerateExtensionMethodScenarios()
    {
        return new[]
        {
            new AccuracyTestScenario(
                "ToCustomer",
                "Extension method used across multiple mappers - should find all usages",
                new ExpectedMcpResults(
                    FindReferences: new ExpectedFindReferencesResult(
                        TotalCount: 4, // Two extension method definitions + two usages
                        References: new[]
                        {
                            new ExpectedReference("ApiContractToDomainMapper.cs", 9, 44, "public static Customer ToCustomer", "Definition"),
                            new ExpectedReference("DtoToDomainMapper.cs", 9, 44, "public static Customer ToCustomer", "Definition"),
                            new ExpectedReference("CustomerController.cs", 25, 33, "request.ToCustomer()", "Call"),
                            new ExpectedReference("CustomerService.cs", 45, 26, "customerDto?.ToCustomer()", "Call")
                        }
                    )
                )
            )
        };
    }
}
using FluentAssertions;
using FluentAssertions.Equivalency;
using FluentAssertions.Execution;
using FluentAssertions.Primitives;
using RoslynAnalyzer.SharedKernel;

namespace Tests.Common.RoslynAnalyzer.Assertions;

public static class ResultTExtensions
{
    public static ResultTAssertions<T> Should<T>(this Result<T> instance) => new ResultTAssertions<T>(instance);
}

public class ResultTAssertions<T> : ReferenceTypeAssertions<Result<T>, ResultTAssertions<T>>
{
    public ResultTAssertions(Result<T> instance) : base(instance) { }

    protected override string Identifier => "Result{T}";

    /// <summary>
    /// Asserts a result is a success.
    /// </summary>
    public AndConstraint<ResultTAssertions<T>> Succeed(string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .ForCondition(Subject.IsSuccess)
            .FailWith(() =>
                new FailReason(
                    @$"Expected {{context:result}} to succeed{{reason}}, but it failed with error ""{Subject.Error}"""));

        return new AndConstraint<ResultTAssertions<T>>(this);
    }

    /// <summary>
    /// Asserts a result is a success with a specified value.
    /// </summary>
    public AndConstraint<ResultTAssertions<T>> SucceedWith(
        T value,
        Func<EquivalencyAssertionOptions<T>, EquivalencyAssertionOptions<T>>? config = null,
        string because = "",
        params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .ForCondition(Subject.IsSuccess)
            .FailWith(() =>
                new FailReason(
                    @$"Expected {{context:result}} to succeed{{reason}}, but it failed with error ""{Subject.Error}"""))
            .Then
            .Given(() => Subject.Value)
            .ForCondition(v =>
            {
                if (config != null)
                {
                    v.Should().BeEquivalentTo(value, config);
                }
                else
                {
                    v.Should().BeEquivalentTo(value);
                }
                return true;
            })
            .FailWith($"Expected {{context:result}} value to be {{0}}, but found {{1}}", value, Subject.Value);

        return new AndConstraint<ResultTAssertions<T>>(this);
    }
    /// <summary>
    /// Asserts a result is a failure.
    /// </summary>
    public AndConstraint<ResultTAssertions<T>> Fail(string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .ForCondition(Subject.IsFailure)
            .FailWith(() =>
                new FailReason(
                    @$"Expected {{context:result}} to fail, but it succeeded with value ""{Subject.Value}"""));

        return new AndConstraint<ResultTAssertions<T>>(this);
    }

    public AndConstraint<ResultTAssertions<T>> FailWith(Error expectedError, string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .ForCondition(Subject.IsFailure)
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to be a failure{reason}, but it was successful.")
            .Then
            .ForCondition(Subject.Error == expectedError)
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to have error {0}{reason}, but found {1}.", expectedError, Subject.Error);

        return new AndConstraint<ResultTAssertions<T>>(this);
    }

    public AndConstraint<ResultTAssertions<T>> FailWith(ValidationError expectedValidationError, string because = "", params object[] becauseArgs)
    {
        // Ensure that the result is a failure
        Execute.Assertion
            .ForCondition(Subject.IsFailure)
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to be a failure{reason}, but it was successful.")
            .Then
            // Verify that the Error in the result is a ValidationError
            .ForCondition(Subject.Error is ValidationError)
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to have a ValidationError{reason}, but found {0}.", Subject.Error.GetType())
            .Then
            // Compare the Errors array element-by-element using SequenceEqual, as arrays are reference types and need explicit comparison
            .ForCondition(((ValidationError)Subject.Error).Errors.SequenceEqual(expectedValidationError.Errors))
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to have validation error {0}{reason}, but found {1}.", expectedValidationError, Subject.Error);

        return new AndConstraint<ResultTAssertions<T>>(this);
    }


    /// <summary>
    /// Asserts a result is a failure with a specified error.
    /// </summary>
    public AndConstraint<ResultTAssertions<T>> FailWith(string error, string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .Given(() => Subject.IsFailure)
            .ForCondition(b => Subject.Error!.Equals(error))
            .FailWith($"Expected {{context:result}} error to be {{0}}, but found {{1}}", error, Subject.Error);

        return new AndConstraint<ResultTAssertions<T>>(this);
    }
}

using FluentAssertions;
using FluentAssertions.Execution;
using FluentAssertions.Primitives;
using RoslynAnalyzer.SharedKernel;

namespace Tests.Common.RoslynAnalyzer.Assertions;

public static class ResultExtensions
{
    public static ResultAssertions Should(this Result instance) =>
        new ResultAssertions(instance);
}

public class ResultAssertions : ReferenceTypeAssertions<Result, ResultAssertions>
{
    public ResultAssertions(Result instance) : base(instance) { }

    protected override string Identifier => "Result";

    /// <summary>
    /// Asserts a result is a success.
    /// </summary>
    public AndConstraint<ResultAssertions> Succeed(string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .ForCondition(Subject.IsSuccess)
            .FailWith(() => new FailReason(@$"Expected {{context:result}} to succeed{{reason}}, but it failed with error ""{Subject.Error}"""));

        return new AndConstraint<ResultAssertions>(this);
    }

    /// <summary>
    /// Asserts a result is a failure.
    /// </summary>
    public AndConstraint<ResultAssertions> Fail(string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .ForCondition(Subject.IsFailure)
            .FailWith(() => new FailReason($"Expected {{context:result}} to fail{{reason}}, but it succeeded"));

        return new AndConstraint<ResultAssertions>(this);
    }

    public AndConstraint<ResultAssertions> FailWith(Error expectedError, string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .ForCondition(Subject.IsFailure)
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to be a failure{reason}, but it was successful.")
            .Then
            .ForCondition(Subject.Error == expectedError)
            .BecauseOf(because, becauseArgs)
            .FailWith("Expected {context:result} to have error {0}{reason}, but found {1}.", expectedError, Subject.Error);

        return new AndConstraint<ResultAssertions>(this);
    }

    public AndConstraint<ResultAssertions> FailWith(ValidationError expectedValidationError, string because = "", params object[] becauseArgs)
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

        return new AndConstraint<ResultAssertions>(this);
    }

    /// <summary>
    /// Asserts a result is a failure with a specified error.
    /// </summary>
    public AndConstraint<ResultAssertions> FailWith(string error, string because = "", params object[] becauseArgs)
    {
        Execute.Assertion
            .BecauseOf(because, becauseArgs)
            .Given(() => Subject.IsFailure)
            .ForCondition(b => Subject.Error!.Equals(error))
            .FailWith($"Expected {{context:result}} error to be {{0}}, but found {{1}}", error, Subject.Error);

        return new AndConstraint<ResultAssertions>(this);
    }
}

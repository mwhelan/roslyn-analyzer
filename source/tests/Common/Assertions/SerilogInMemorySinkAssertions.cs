using FluentAssertions;
using RoslynAnalyzer.SharedKernel;
using Serilog.Events;
using Serilog.Sinks.InMemory;
using Serilog.Sinks.InMemory.Assertions;
using Xunit.Sdk;

namespace Tests.Common.RoslynAnalyzer.Assertions;

/// <summary>
/// Extensions for Serilog's InMemorySink to provide fluent assertions on logged messages.
/// These methods facilitate assertions against specific log levels and message contents,
/// allowing for both template-based and fully rendered message assertions.
/// The 'isTemplate' method parameter is crucial for distinguishing between asserting against
/// a message template (where placeholders like '{PropertyName}' are used) versus
/// a fully rendered message. It defaults to true because asserting against message templates
/// is the more common scenario and aligns with Serilog's structured logging approach.
/// </summary>
public static class InMemorySinkExtensions
{
    /// <summary>
    /// Asserts that an Error log message exists that matches the given message template.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="messageTemplate">The message template to match against logged messages.</param>
    /// <param name="expectedException">The expected exception</param>
    /// <param name="nThItem">the n-th item of the matching events</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveError(this InMemorySink logger, string messageTemplate, Exception? expectedException = null, int nThItem = 1)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Error, messageTemplate, isTemplate: true, expectedException, nThItem);
    }

    /// <summary>
    /// Asserts that an Error log message exists that matches the fully rendered message provided.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="renderedMessage">The fully rendered message to match against logged messages.</param>
    /// <param name="expectedException">The expected exception</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveError(this InMemorySink logger, RenderedMessage renderedMessage, Exception? expectedException = null)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Error, renderedMessage.Value, isTemplate: false, expectedException);
    }

    /// <summary>
    /// Asserts that an Error log message exists with a structured Error object using a message template.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="messageTemplate">The message template to match against logged messages.</param>
    /// <param name="expectedError">The expected Error object.</param>
    public static void ShouldHaveError(this InMemorySink logger, string messageTemplate, Error expectedError)
    {
        logger.ShouldHaveError(messageTemplate)
            .WithProperty("Error").HavingADestructuredObject().WithProperty("Code").WithValue(expectedError.Code)
            .And.WithProperty("Error").HavingADestructuredObject().WithProperty("Description").WithValue(expectedError.Description)
            .And.WithProperty("Error").HavingADestructuredObject().WithProperty("Type").WithValue(expectedError.Type);
    }

    /// <summary>
    /// Asserts that an Error log message exists with a structured Error object using a rendered message.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="renderedMessage">The fully rendered message to match against logged messages.</param>
    /// <param name="expectedError">The expected Error object.</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static void ShouldHaveError(this InMemorySink logger, RenderedMessage renderedMessage, Error expectedError)
    {
        logger.ShouldHaveError(renderedMessage)
            .WithProperty("Error").HavingADestructuredObject().WithProperty("Code").WithValue(expectedError.Code)
            .And.WithProperty("Error").HavingADestructuredObject().WithProperty("Description").WithValue(expectedError.Description)
            .And.WithProperty("Error").HavingADestructuredObject().WithProperty("Type").WithValue(expectedError.Type);
    }

    /// <summary>
    /// Asserts that an Information log message exists that matches the given message template.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="messageTemplate">The message template to match against logged messages.</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveInformation(this InMemorySink logger, string messageTemplate)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Information, messageTemplate, isTemplate: true);
    }

    /// <summary>
    /// Asserts that an Information log message exists that matches the fully rendered message provided.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="renderedMessage">The fully rendered message to match against logged messages.</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveInformation(this InMemorySink logger, RenderedMessage renderedMessage)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Information, renderedMessage.Value, isTemplate: false);
    }

    /// <summary>
    /// Asserts that an Information log message exists that matches the fully rendered message provided.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="renderedMessage">The fully rendered message to match against logged messages.</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveTrace(this InMemorySink logger, RenderedMessage renderedMessage)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Verbose, renderedMessage.Value, isTemplate: false);
    }

    /// <summary>
    /// Asserts that a Debug log message exists that matches the given message template.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="messageTemplate">The message template to match against logged messages.</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveDebug(this InMemorySink logger, string messageTemplate)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Debug, messageTemplate, isTemplate: true);
    }

    /// <summary>
    /// Asserts that a Debug log message exists that matches the fully rendered message provided.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="renderedMessage">The fully rendered message to match against logged messages.</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveDebug(this InMemorySink logger, RenderedMessage renderedMessage)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Debug, renderedMessage.Value, isTemplate: false);
    }

    /// <summary>
    /// Asserts that a Warning log message exists that matches the given message template.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="messageTemplate">The message template to match against logged messages.</param>
    /// <param name="expectedException">The expected exception</param>
    /// <param name="nThItem">the n-th item of the matching events</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveWarning(this InMemorySink logger, string messageTemplate, Exception? expectedException = null, int nThItem = 1)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Warning, messageTemplate, isTemplate: true, expectedException, nThItem: nThItem);
    }

    /// <summary>
    /// Asserts that a Warning log message exists that matches the fully rendered message provided.
    /// </summary>
    /// <param name="logger">The InMemorySink logger instance.</param>
    /// <param name="renderedMessage">The fully rendered message to match against logged messages.</param>
    /// <param name="expectedException">The expected exception</param>
    /// <param name="nThItem">the n-th item of the matching events</param>
    /// <returns>A LogEventAssertion object for further assertions.</returns>
    public static LogEventAssertion ShouldHaveWarning(this InMemorySink logger, RenderedMessage renderedMessage, Exception? expectedException = null)
    {
        return ShouldHaveLogMessage(logger, LogEventLevel.Warning, renderedMessage.Value, isTemplate: false, expectedException);
    }

    public static void ShouldHaveCount(this InMemorySink logger, int count)
    {
        logger.LogEvents.Should().HaveCount(count);
    }

    public static void ShouldHaveCount(this InMemorySink logger, LogEventLevel level, int count)
    {
        logger.LogEvents.Where(x => x.Level == level).Should().HaveCount(count);
    }

    /// <summary>
    /// Asserts that there exists at least one log event with a specified scope containing the given key.
    /// Optionally checks for a specific value associated with that key within the scope.
    /// </summary>
    /// <param name="logger">The InMemory logger instance.</param>
    /// <param name="expectedKey">The key expected to be present within the scope.</param>
    /// <param name="expectedValue">Optional. The specific value associated with the expected key within the scope.</param>
    /// <exception cref="Xunit.Sdk.XunitException">Thrown when the expected key (and value, if specified) is not found within any scope.</exception>
    public static void ShouldHaveScope(this InMemorySink logger, string expectedKey, string? expectedValue = null)
    {
        if (!HasScope(logger, expectedKey, expectedValue))
        {
            var message = expectedValue is null
                ? $"Expected to find a scope with key '{expectedKey}', but none was found."
                : $"Expected to find a scope with key '{expectedKey}' and value '{expectedValue}', but none was found.";
            throw new XunitException(message);
        }
    }

    /// <summary>
    /// Asserts that no log event exists with a specified scope containing the given key.
    /// </summary>
    /// <param name="logger">The InMemory logger instance.</param>
    /// <param name="expectedKey">The key expected not to be present within any scope.</param>
    /// <exception cref="Xunit.Sdk.XunitException">Thrown when the specified key is found within the scope of any logged event.</exception>
    public static void ShouldNotHaveScope(this InMemorySink logger, string expectedKey)
    {
        if (HasScope(logger, expectedKey))
        {
            throw new XunitException($"Expected not to find a scope with key '{expectedKey}', but it was found.");
        }
    }

    private static bool HasScope(InMemorySink logger, string expectedKey, string? expectedValue = null)
    {
        return logger.LogEvents.Any(logEvent =>
        {
            if (!logEvent.Properties.TryGetValue("Scope", out var scopeProperty))
            {
                return false;
            }

            var scopeString = scopeProperty.ToString();
            var expectedPattern = expectedValue is null
                ? $"\"{expectedKey}\""
                : $"\"{expectedKey}\": \"{expectedValue}\"";
            return scopeString.Contains(expectedPattern);
        });
    }

    private static LogEventAssertion ShouldHaveLogMessage(InMemorySink logger, LogEventLevel level, string message, bool isTemplate, Exception? expectedException = null, int nThItem = 1)
    {
        var logEvents = logger.LogEvents.Where(le => le.Level == level).ToList();

        // Filter log events based on message content and the presence of an equivalent exception.
        var matchingLogEvents = logEvents.Where(le =>
            (isTemplate ? le.MessageTemplate.Text == message : RenderLogEventMessage(le) == message) &&
            (expectedException == null || le.Exception != null && AreExceptionsEquivalent(le.Exception, expectedException))
        ).ToList();

        // Construct a detailed error message if no matching log events are found.
        if (!matchingLogEvents.Any())
        {
            var allLogsDetails = logEvents.Select(le =>
            {
                var renderedMessage = RenderLogEventMessage(le); // Render the log message for display.
                var exceptionInfo = le.Exception != null ? $"Exception Type: \"{le.Exception.GetType().Name}\", Message: \"{le.Exception.Message}\"" : "No Exception";
                return $"{le.Level}: Template \"{le.MessageTemplate.Text}\" Rendered \"{renderedMessage}\" ({exceptionInfo})";
            });

            var allLogs = string.Join(Environment.NewLine, allLogsDetails);
            throw new XunitException(
                $"Expected to find log with level {level} and message {(isTemplate ? "template" : "rendered as")} '{message}'" +
                $"{(expectedException != null ? " containing an equivalent exception" : "")}, but none was found. All logs at this level:{Environment.NewLine}{allLogs}");
        }

        nThItem--;
        return new LogEventAssertion(message, matchingLogEvents[nThItem]);
    }

    private static bool AreExceptionsEquivalent(Exception actual, Exception expected)
    {
        return actual.GetType() == expected.GetType() && actual.Message == expected.Message;
    }

    private static string RenderLogEventMessage(LogEvent logEvent)
    {
        // Use Serilog's rendering to produce the fully rendered log message.
        return logEvent.MessageTemplate.Render(logEvent.Properties, null);
    }

    //private static string RenderLogEventProperties(LogEvent logEvent)
    //{
    //    // Simplify the display of log event properties for clarity in error messages.
    //    return string.Join(", ", logEvent.Properties.Select(kvp =>
    //    {
    //        // Properly render each property value.
    //        var propertyValue = kvp.Value.ToString() ?? "";
    //        // Optionally, trim quotes if propertyValue is already quoted.
    //        return $"{kvp.Key}: {propertyValue.Trim('"')}";
    //    }));
    //}
}

public class RenderedMessage
{
    public string Value { get; }

    private RenderedMessage(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Represents a fully rendered log message. This is distinct from a Serilog message template.
    /// </summary>
    /// <remarks>
    /// Asserting against message templates is the standard way to verify that logs contain the expected 
    /// structured data.  Use RenderedMessage when you need to verify the complete, rendered output of a log message, 
    /// especially when the exact wording is important, or when testing logs that are not structured 
    /// (or when the structure is irrelevant to the test).
    /// </remarks>
    public static RenderedMessage From(string value) => new(value);
}

public static class LogEventAssertionExtensions
{
    public static AndConstraint<LogEventAssertion> WithScalarProperty<T>(
        this LogEventAssertion assertion,
        string propertyName,
        T expectedValue)
    {
        if (!TryGetPropertyValue(assertion, propertyName, out var propertyValue))
        {
            throw new XunitException($"Expected to find property '{propertyName}' but it was not found.");
        }

        propertyValue.Should().Be(expectedValue!.ToString());

        return new AndConstraint<LogEventAssertion>(assertion);
    }

    private static bool TryGetPropertyValue(LogEventAssertion assertion, string propertyName, out string propertyValue)
    {
        var logEvent = assertion.Subject;

        if (logEvent.Properties.TryGetValue(propertyName, out var value))
        {
            propertyValue = value.ToString().Trim('\"'); // Remove surrounding quotes if present;
            return true;
        }

        propertyValue = string.Empty;
        return false;
    }
}

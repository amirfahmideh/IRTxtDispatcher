using IRTxtDispatcher.DTO;
using NUnit.Framework;

namespace IRTxtDispatcher.Test;

public class SmsIrTests
{
    private static IRTxtDispatcherOperation CreateOperation(string? apiKey, string? lineNumber = null)
    {
        return new IRTxtDispatcherOperation(SupportedImplementationType.SMSIR, new SendConfiguration
        {
            ApiKey = apiKey,
            LineNumber = lineNumber
        });
    }

    [TestCase(null, "123", "API_KEY")]
    [TestCase("test-key", "invalid", "LINE_NUMBER")]
    [TestCase("test-key", "0", "LINE_NUMBER")]
    public async Task StandardMessageInvalidConfiguration(string? apiKey, string lineNumber, string errorCode)
    {
        var operation = CreateOperation(apiKey, lineNumber);
        var result = await operation.SendAsync(new List<Send>
        {
            new Send { Number = "09120000000", Message = "Test" }
        });

        Assert.That(result.Count, Is.EqualTo(1));
        Assert.That(result[0].IsSuccess, Is.False);
        Assert.That(result[0].ErrorCode, Is.EqualTo(errorCode));
    }

    [Test]
    public async Task StandardMessageInvalidInput()
    {
        var operation = CreateOperation("test-key", "123");
        var results = await operation.SendAsync(new List<Send>
        {
            new Send { Number = "123", Message = "Test" },
            new Send { Number = "09120000000", Message = " " }
        });

        Assert.That(results.Count, Is.EqualTo(2));
        Assert.That(results[0].IsSuccess, Is.False);
        Assert.That(results[0].ErrorCode, Is.EqualTo("MOBILE"));
        Assert.That(results[1].IsSuccess, Is.False);
        Assert.That(results[1].ErrorCode, Is.EqualTo("MESSAGE"));
    }

    [TestCase(null, "09120000000", "1", "API_KEY")]
    [TestCase("test-key", "123", "1", "MOBILE")]
    [TestCase("test-key", "09120000000", "0", "TEMPLATE_ID")]
    public async Task TemplateInvalidInput(string? apiKey, string number, string templateId, string errorCode)
    {
        var operation = CreateOperation(apiKey);
        var results = await operation.SendTemplateAsync(new List<TemplateSend>
        {
            new TemplateSend
            {
                Number = number,
                TemplateId = templateId,
                Parameters = new Dictionary<string, string> { ["CODE"] = "123456" }
            }
        });

        Assert.That(results.Count, Is.EqualTo(1));
        var result = results[0];

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo(errorCode));
        Assert.That(result.Message, Is.Empty);
        Assert.That(result.UniqueId, Is.Empty);
    }

    [TestCase("", "123456")]
    [TestCase("CODE", " ")]
    public async Task TemplateInvalidParameter(string name, string value)
    {
        var operation = CreateOperation("test-key");
        var results = await operation.SendTemplateAsync(new List<TemplateSend>
        {
            new TemplateSend
            {
                Number = "09120000000",
                TemplateId = "1",
                Parameters = new Dictionary<string, string> { [name] = value }
            }
        });

        Assert.That(results.Count, Is.EqualTo(1));
        var result = results[0];

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("PARAMETERS"));
        Assert.That(result.Message, Is.Empty);
    }

    [Test]
    public async Task TemplateWithoutParameters()
    {
        var operation = CreateOperation("test-key");
        var results = await operation.SendTemplateAsync(new List<TemplateSend>
        {
            new TemplateSend
            {
                Number = "09120000000",
                TemplateId = "1",
                Parameters = new Dictionary<string, string>()
            }
        });

        Assert.That(results.Count, Is.EqualTo(1));
        var result = results[0];

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("PARAMETERS"));
    }

    [TestCase(SupportedImplementationType.NEGIN)]
    [TestCase(SupportedImplementationType.KAVENEGAR)]
    public async Task TemplateUnsupportedProvider(SupportedImplementationType provider)
    {
        var operation = new IRTxtDispatcherOperation(provider, new SendConfiguration());
        await Assert.ThrowsAsync<NotSupportedException>(async () =>
        {
            await operation.SendTemplateAsync(new List<TemplateSend>
            {
                new TemplateSend
                {
                    Number = "09120000000",
                    TemplateId = "1",
                    Parameters = new Dictionary<string, string> { ["CODE"] = "123456" }
                }
            });
        });
    }
}

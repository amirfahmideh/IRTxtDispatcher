using IPE.SmsIrClient.Models.Requests;
using IRTxtDispatcher.DTO;
using IRTxtDispatcher.Implementation;
using VerifyResponse = IPE.SmsIrClient.Models.Results.SmsIrResult<IPE.SmsIrClient.Models.Results.VerifySendResult>;
using VerifyResult = IPE.SmsIrClient.Models.Results.VerifySendResult;

namespace IRTxtDispatcher.Test;

public class SmsIrTemplateListTests
{
    private static IRTxtDispatcherOperation CreateOperation(string? apiKey = "test-key")
    {
        return new IRTxtDispatcherOperation(SupportedImplementationType.SMSIR,
            new SendConfiguration { ApiKey = apiKey });
    }

    private static TemplateSend CreateMessage(string number = "09120000000", string templateId = "1", string code = "123456")
    {
        return new TemplateSend
        {
            Number = number,
            TemplateId = templateId,
            Parameters = new Dictionary<string, string> { ["CODE"] = code }
        };
    }

    [Test]
    public async Task EmptyList()
    {
        var results = await CreateOperation().SendTemplateAsync(new List<TemplateSend>());
        Assert.That(results, Is.Empty);
    }

    [Test]
    public async Task NullList()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await CreateOperation().SendTemplateAsync(null!));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("registerverify")]
    [TestCase("-1")]
    [TestCase("2147483648")]
    [TestCase("1.5")]
    public async Task InvalidSmsIrTemplateId(string? templateId)
    {
        var results = await CreateOperation().SendTemplateAsync(new List<TemplateSend>
        {
            CreateMessage(templateId: templateId!)
        });

        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].IsSuccess, Is.False);
        Assert.That(results[0].ErrorCode, Is.EqualTo("TEMPLATE_ID"));
    }

    [Test]
    public async Task MissingApiKeyForList()
    {
        var results = await CreateOperation(null).SendTemplateAsync(new List<TemplateSend>
        {
            CreateMessage(), CreateMessage("09120000001")
        });

        Assert.That(results.Count, Is.EqualTo(2));
        Assert.That(results.Select(r => r.ErrorCode), Is.EqualTo(new[] { "API_KEY", "API_KEY" }));
        Assert.That(results.All(r => !r.IsSuccess), Is.True);
    }

    [Test]
    public async Task MixedResultsKeepOrderAndContinueAfterFailure()
    {
        var provider = new SmsIrImpl();
        var calls = new List<(string Mobile, int TemplateId, string Name, string Value)>();

        // The sender is replaced for this test; no SMS.ir request is made.
        Task<VerifyResponse> Send(string mobile, int templateId, VerifySendParameter[] parameters)
        {
            calls.Add((mobile, templateId, parameters[0].Name, parameters[0].Value));
            return calls.Count switch
            {
                1 => Task.FromResult(new VerifyResponse { Status = 1, Data = new VerifyResult { MessageId = 101 } }),
                2 => Task.FromResult(new VerifyResponse { Status = 2 }),
                3 => Task.FromException<VerifyResponse>(new HttpRequestException("test failure")),
                4 => Task.FromResult<VerifyResponse>(null!),
                5 => Task.FromResult(new VerifyResponse { Status = 1, Data = new VerifyResult { MessageId = 0 } }),
                6 => Task.FromResult(new VerifyResponse { Status = 1, Data = new VerifyResult { MessageId = 102 } }),
                _ => throw new InvalidOperationException("Unexpected send attempt")
            };
        }

        var messages = new List<TemplateSend>
        {
            CreateMessage("09120000000", "11", "111111"),
            CreateMessage("123"),
            null!,
            CreateMessage("09120000001", "12"),
            CreateMessage("09120000002", "13"),
            CreateMessage("09120000003", "14"),
            CreateMessage("09120000004", "15"),
            CreateMessage("09120000000", "16", "222222")
        };

        var results = await provider.SendTemplateAsync(new SendConfiguration { ApiKey = "test-key" }, messages, Send);

        Assert.That(results.Count, Is.EqualTo(messages.Count));
        Assert.That(results.Select(r => r.Number), Is.EqualTo(messages.Select(m => m?.Number ?? string.Empty)));
        Assert.That(results.Select(r => r.ErrorCode), Is.EqualTo(new[]
        {
            "", "MOBILE", "MESSAGE", "2", "HttpRequestException", "NO_RESPONSE", "NO_MESSAGE_ID", ""
        }));
        Assert.That(results.Select(r => r.IsSuccess), Is.EqualTo(new[] { true, false, false, false, false, false, false, true }));
        Assert.That(results.Select(r => r.UniqueId), Is.EqualTo(new[] { "101", "", "", "", "", "", "", "102" }));
        Assert.That(results.All(r => r.Message == string.Empty && r.LineNumber == string.Empty), Is.True);
        Assert.That(calls.Count, Is.EqualTo(6));
        Assert.That(calls.Select(c => c.TemplateId), Is.EqualTo(new[] { 11, 12, 13, 14, 15, 16 }));
        Assert.That(calls[0], Is.EqualTo(("9120000000", 11, "CODE", "111111")));
        Assert.That(calls[5], Is.EqualTo(("9120000000", 16, "CODE", "222222")));
    }
}

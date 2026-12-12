using System.Globalization;
using IPE.SmsIrClient;
using IPE.SmsIrClient.Models.Requests;
using IRTxtDispatcher.DTO;
using IRTxtDispatcher.Interface;
using VerifyResponse = IPE.SmsIrClient.Models.Results.SmsIrResult<IPE.SmsIrClient.Models.Results.VerifySendResult>;

namespace IRTxtDispatcher.Implementation;

public class SmsIrImpl : IOperation
{
    public string ServerUrl => "https://api.sms.ir/v1/";

    public string ImplementSummery()
    {
        return "SMS.ir";
    }

    public async Task<List<SendResult>> SendAsync(SendConfiguration configuration, List<Send> messages)
    {
        List<SendResult> sendingResults = [];

        if (string.IsNullOrWhiteSpace(configuration.ApiKey))
        {
            foreach (var message in messages)
                sendingResults.Add(Failed(configuration, message, "API_KEY", "کلید API وارد نشده است"));
            return sendingResults;
        }

        if (!long.TryParse(configuration.LineNumber, NumberStyles.None, CultureInfo.InvariantCulture, out long lineNumber) || lineNumber <= 0)
        {
            foreach (var message in messages)
                sendingResults.Add(Failed(configuration, message, "LINE_NUMBER", "شماره خط ارسال معتبر نیست"));
            return sendingResults;
        }

        SmsIr api = new SmsIr(configuration.ApiKey);
        foreach (var message in messages)
        {
            string mobile = NormalizeMobile(message.Number);
            if (!IsValidMobile(mobile))
            {
                sendingResults.Add(Failed(configuration, message, "MOBILE", "شماره موبایل معتبر نیست"));
                continue;
            }

            if (string.IsNullOrWhiteSpace(message.Message))
            {
                sendingResults.Add(Failed(configuration, message, "MESSAGE", "متن پیامک خالی است"));
                continue;
            }

            try
            {
                // Send separately to keep the result for each recipient.
                var response = await api.BulkSendAsync(lineNumber, message.Message, new[] { mobile });
                var messageId = response?.Data?.MessageIds?.FirstOrDefault();

                if (response == null || response.Status != 1)
                {
                    sendingResults.Add(Failed(configuration, message, response?.Status.ToString() ?? "NO_RESPONSE", "درخواست ارسال پیامک ناموفق بود"));
                    continue;
                }

                if (!messageId.HasValue || messageId.Value <= 0)
                {
                    sendingResults.Add(Failed(configuration, message, "NO_MESSAGE_ID", "سرویس شناسه معتبر پیامک برنگرداند"));
                    continue;
                }

                sendingResults.Add(new SendResult
                {
                    IsSuccess = true,
                    UniqueId = messageId.Value.ToString(CultureInfo.InvariantCulture),
                    Number = message.Number ?? string.Empty,
                    Message = message.Message,
                    LineNumber = configuration.LineNumber ?? string.Empty,
                    ErrorCode = string.Empty,
                    ErrorTitle = string.Empty
                });
            }
            catch (Exception ex)
            {
                sendingResults.Add(Failed(configuration, message, ex.GetType().Name, "خطا در ارتباط یا ارسال پیامک"));
            }
        }
        return sendingResults;
    }

    public Task<List<SendResult>> SendTemplateAsync(SendConfiguration configuration, List<TemplateSend> messages)
    {
        SmsIr? api = null;
        return SendTemplateAsync(configuration, messages, (mobile, templateId, parameters) =>
        {
            api ??= new SmsIr(configuration.ApiKey!);
            return api.VerifySendAsync(mobile, templateId, parameters);
        });
    }

    internal async Task<List<SendResult>> SendTemplateAsync(SendConfiguration configuration, List<TemplateSend> messages,
        Func<string, int, VerifySendParameter[], Task<VerifyResponse>> sendAsync)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(messages);

        List<SendResult> results = [];
        foreach (var message in messages)
            results.Add(await SendTemplateMessageAsync(configuration, message, sendAsync));

        return results;
    }

    private static async Task<SendResult> SendTemplateMessageAsync(SendConfiguration configuration, TemplateSend? message,
        Func<string, int, VerifySendParameter[], Task<VerifyResponse>> sendAsync)
    {
        SendResult result = new SendResult
        {
            Number = message?.Number ?? string.Empty,
            Message = string.Empty,
            LineNumber = string.Empty,
            UniqueId = string.Empty,
            ErrorCode = string.Empty,
            ErrorTitle = string.Empty
        };

        if (string.IsNullOrWhiteSpace(configuration.ApiKey))
        {
            result.ErrorCode = "API_KEY";
            result.ErrorTitle = "کلید API وارد نشده است";
            return result;
        }

        if (message == null)
        {
            result.ErrorCode = "MESSAGE";
            result.ErrorTitle = "پیامک قالب دار معتبر نیست";
            return result;
        }

        string mobile = NormalizeMobile(message.Number);
        if (!IsValidMobile(mobile))
        {
            result.ErrorCode = "MOBILE";
            result.ErrorTitle = "شماره موبایل معتبر نیست";
            return result;
        }

        if (!int.TryParse(message.TemplateId, NumberStyles.None, CultureInfo.InvariantCulture, out int templateId) || templateId <= 0)
        {
            result.ErrorCode = "TEMPLATE_ID";
            result.ErrorTitle = "شناسه قالب معتبر نیست";
            return result;
        }

        if (message.Parameters == null || message.Parameters.Count == 0 ||
            message.Parameters.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value)))
        {
            result.ErrorCode = "PARAMETERS";
            result.ErrorTitle = "پارامترهای قالب معتبر نیستند";
            return result;
        }

        try
        {
            var parameters = message.Parameters
                .Select(p => new VerifySendParameter(p.Key, p.Value))
                .ToArray();

            var response = await sendAsync(mobile, templateId, parameters);
            if (response == null || response.Status != 1)
            {
                result.ErrorCode = response?.Status.ToString() ?? "NO_RESPONSE";
                result.ErrorTitle = "درخواست ارسال پیامک قالب دار ناموفق بود";
                return result;
            }

            if (response.Data == null || response.Data.MessageId <= 0)
            {
                result.ErrorCode = "NO_MESSAGE_ID";
                result.ErrorTitle = "سرویس شناسه معتبر پیامک برنگرداند";
                return result;
            }

            result.IsSuccess = true;
            result.UniqueId = response.Data.MessageId.ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            result.ErrorCode = ex.GetType().Name;
            result.ErrorTitle = "خطا در ارتباط یا ارسال پیامک";
        }

        return result;
    }

    private static string NormalizeMobile(string? number)
    {
        string mobile = number?.Trim() ?? string.Empty;
        if (mobile.Length == 11 && mobile.StartsWith("09", StringComparison.Ordinal))
            mobile = mobile[1..];

        return mobile;
    }

    private static bool IsValidMobile(string mobile)
    {
        return mobile.Length == 10 && mobile.StartsWith("9", StringComparison.Ordinal)
            && mobile.All(c => c >= '0' && c <= '9');
    }

    private static SendResult Failed(SendConfiguration configuration, Send message, string code, string title)
    {
        return new SendResult
        {
            IsSuccess = false,
            ErrorCode = code,
            ErrorTitle = title,
            UniqueId = string.Empty,
            Number = message.Number ?? string.Empty,
            Message = message.Message ?? string.Empty,
            LineNumber = configuration.LineNumber ?? string.Empty
        };
    }
}

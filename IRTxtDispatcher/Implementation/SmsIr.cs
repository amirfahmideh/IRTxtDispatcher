using System.Globalization;
using IPE.SmsIrClient;
using IRTxtDispatcher.DTO;
using IRTxtDispatcher.Interface;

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
            string mobile = message.Number?.Trim() ?? string.Empty;
            if (mobile.Length == 11 && mobile.StartsWith("09", StringComparison.Ordinal))
                mobile = mobile[1..];

            if (mobile.Length != 10 || !mobile.StartsWith("9", StringComparison.Ordinal) || mobile.Any(c => c < '0' || c > '9'))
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

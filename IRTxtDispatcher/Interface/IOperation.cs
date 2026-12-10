using IRTxtDispatcher.DTO;

namespace IRTxtDispatcher.Interface
{
    internal interface IOperation
    {
        Task<List<SendResult>> SendAsync(SendConfiguration configuration, List<Send> messages);
        Task<SendResult> SendTemplateAsync(SendConfiguration configuration, TemplateSend message)
        {
            throw new NotSupportedException("ارسال پیامک قالب دار برای این سرویس پیاده سازی نشده است");
        }
        string ImplementSummery();
        string ServerUrl { get; }
    }
}
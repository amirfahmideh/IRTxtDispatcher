using IRTxtDispatcher.DTO;

namespace IRTxtDispatcher.Interface
{
    internal interface IOperation
    {
        Task<List<SendResult>> SendAsync(SendConfiguration configuration, List<Send> messages);
        Task<List<SendResult>> SendTemplateAsync(SendConfiguration configuration, List<TemplateSend> messages)
        {
            throw new NotSupportedException("ارسال پیامک قالب دار برای این سرویس پیاده سازی نشده است");
        }
        string ImplementSummery();
        string ServerUrl { get; }
    }
}
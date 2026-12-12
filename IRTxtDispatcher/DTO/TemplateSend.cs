namespace IRTxtDispatcher.DTO;
public class TemplateSend
{
    public required string Number { get; set; }
    public required string TemplateId { get; set; }
    public required Dictionary<string, string> Parameters { get; set; }
}

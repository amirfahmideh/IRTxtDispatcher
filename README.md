# IRTxtDispatcher

رابط سراسری برای اتصال ارسال پیام کوتاه به تمامی خدمات دهندگاه پیام کوتاه در ایران

# شرکت های پشتیبان کننده

- نگین ارتباط الماس
- کاوه نگار
- SMS.ir

## SMS.ir

### ارسال پیامک معمولی

```csharp
using IRTxtDispatcher;
using IRTxtDispatcher.DTO;

var operation = new IRTxtDispatcherOperation(
    SupportedImplementationType.SMSIR,
    new SendConfiguration
    {
        ApiKey = Environment.GetEnvironmentVariable("SMSIR_API_KEY"),
        LineNumber = "YOUR_LINE_NUMBER"
    });

var results = await operation.SendAsync(new List<Send>
{
    new Send { Number = "09120000000", Message = "Test message" }
});
```

### ارسال پیامک قالب‌دار

```csharp
using IRTxtDispatcher;
using IRTxtDispatcher.DTO;

var operation = new IRTxtDispatcherOperation(
    SupportedImplementationType.SMSIR,
    new SendConfiguration
    {
        ApiKey = Environment.GetEnvironmentVariable("SMSIR_API_KEY")
    });

var results = await operation.SendTemplateAsync(new List<TemplateSend>
{
    new TemplateSend
    {
        Number = "09120000000",
        TemplateId = "123456",
        Parameters = new Dictionary<string, string> { ["CODE"] = "123456" }
    },
    new TemplateSend
    {
        Number = "09120000001",
        TemplateId = "123456",
        Parameters = new Dictionary<string, string> { ["CODE"] = "654321" }
    }
});
```

---
<a href="https://www.coffeebede.com/amirfahmideh"><img class="img-fluid" src="https://coffeebede.ir/DashboardTemplateV2/app-assets/images/banner/default-yellow.svg" /></a>

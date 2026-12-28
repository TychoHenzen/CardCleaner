using System;
using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

public static class AutomationInboxes
{
    public static IAutomationInbox Create(Func<AutomationRequest, Task<string>> execute) =>
        new AutomationInbox(execute);
}

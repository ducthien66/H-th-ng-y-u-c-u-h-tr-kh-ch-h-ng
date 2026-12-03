using Support.Contracts.Enums;
using Support.Infrastructure.Assignment;

namespace Support.Tests;

public sealed class TicketAssignmentRuleEngineTests
{
    private readonly TicketAssignmentRuleEngine _engine = new();

    [Theory]
    [InlineData("Lỗi thanh toán hóa đơn", "Không thanh toán được qua thẻ", TicketPriority.High, null, "Billing Support", "billing-lead")]
    [InlineData("Invoice question", "Need copy of invoice", TicketPriority.Low, null, "Billing Support", "billing-specialist")]
    [InlineData("Cannot login", "Forgot password and 2FA locked", TicketPriority.Urgent, null, "Identity & Security", "security-oncall")]
    [InlineData("App crash", "Getting HTTP 500 error on API", TicketPriority.Medium, null, "Technical Tier 1", "tech-tier1-agent")]
    [InlineData("API down", "Production 500 error", TicketPriority.Urgent, null, "Technical Tier 2", "tech-tier2-oncall")]
    [InlineData("Cần hỗ trợ gấp", "Khách hàng VIP cần xử lý ngay", TicketPriority.Urgent, null, "Escalation Desk", "duty-manager")]
    [InlineData("Hỏi thông tin", "Cho hỏi giờ làm việc", TicketPriority.Low, null, "General Support", "general-support-pool")]
    public void Decide_ReturnsExpectedGroupAndAssignee(
        string title,
        string content,
        TicketPriority priority,
        string? category,
        string expectedGroup,
        string expectedAssignee)
    {
        var decision = _engine.Decide(title, content, priority, category);

        Assert.Equal(expectedGroup, decision.AssignedGroup);
        Assert.Equal(expectedAssignee, decision.Assignee);
    }
}

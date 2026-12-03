using Support.Contracts.Enums;

namespace Support.Infrastructure.Assignment;

public sealed record TicketAssignmentDecision(
    string AssignedGroup,
    string Assignee,
    string MatchedRule);

public interface ITicketAssignmentRuleEngine
{
    TicketAssignmentDecision Decide(string title, string content, TicketPriority priority, string? category);
}

public sealed class TicketAssignmentRuleEngine : ITicketAssignmentRuleEngine
{
    private sealed record AssignmentRule(
        string Name,
        string[] Keywords,
        string Group,
        string StandardAssignee,
        string HighPriorityAssignee,
        string? HighPriorityGroup = null);

    private static readonly AssignmentRule[] Rules =
    [
        new(
            Name: "BillingRule",
            Keywords: ["payment", "billing", "invoice", "refund", "charge", "thanh toán", "hóa đơn", "hoàn tiền", "giao dịch"],
            Group: "Billing Support",
            StandardAssignee: "billing-specialist",
            HighPriorityAssignee: "billing-lead"),
        new(
            Name: "SecurityRule",
            Keywords: ["login", "password", "account", "auth", "security", "2fa", "locked", "đăng nhập", "mật khẩu", "tài khoản", "bảo mật", "khóa"],
            Group: "Identity & Security",
            StandardAssignee: "iam-specialist",
            HighPriorityAssignee: "security-oncall"),
        new(
            Name: "TechnicalRule",
            Keywords: ["bug", "error", "crash", "500", "timeout", "api", "down", "slow", "lỗi", "sự cố", "treo", "không hoạt động"],
            Group: "Technical Tier 1",
            StandardAssignee: "tech-tier1-agent",
            HighPriorityAssignee: "tech-tier2-oncall",
            HighPriorityGroup: "Technical Tier 2")
    ];

    public TicketAssignmentDecision Decide(string title, string content, TicketPriority priority, string? category)
    {
        var combined = $"{category} {title} {content}".ToLowerInvariant();
        var isElevated = priority is TicketPriority.High or TicketPriority.Urgent;

        foreach (var rule in Rules)
        {
            if (rule.Keywords.Any(combined.Contains))
            {
                var group = isElevated && rule.HighPriorityGroup is not null
                    ? rule.HighPriorityGroup
                    : rule.Group;
                var assignee = isElevated ? rule.HighPriorityAssignee : rule.StandardAssignee;

                return new TicketAssignmentDecision(group, assignee, rule.Name);
            }
        }

        if (priority == TicketPriority.Urgent)
        {
            return new TicketAssignmentDecision(
                AssignedGroup: "Escalation Desk",
                Assignee: "duty-manager",
                MatchedRule: "UrgentPriorityFallback");
        }

        return new TicketAssignmentDecision(
            AssignedGroup: "General Support",
            Assignee: priority == TicketPriority.High ? "senior-support-agent" : "general-support-pool",
            MatchedRule: "DefaultRule");
    }
}

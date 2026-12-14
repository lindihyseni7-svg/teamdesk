using TeamDesk.Domain.Enums;

namespace TeamDesk.Infrastructure.Persistence.Seed;

/// <summary>Realistic ticket texts for the demo data.</summary>
internal static class DemoTicketTemplates
{
    public record Template(string Title, string Description, string Category, TicketPriority Priority);

    public static readonly Template[] All =
    [
        new("Cannot log in after password reset", "I reset my password but the login page still says the password is wrong.", "Account & login", TicketPriority.High),
        new("Two-factor code never arrives", "The SMS with the verification code does not arrive on my phone.", "Account & login", TicketPriority.High),
        new("Invoice shows the wrong company name", "Our December invoice is addressed to our old company name.", "Billing", TicketPriority.Low),
        new("Charged twice this month", "My card was charged twice for the same subscription on the 3rd.", "Billing", TicketPriority.Urgent),
        new("Export to Excel creates an empty file", "When I export the monthly report, the downloaded .xlsx file is empty.", "Technical issue", TicketPriority.Medium),
        new("Dashboard loads very slowly", "The dashboard takes more than 20 seconds to load since yesterday.", "Technical issue", TicketPriority.High),
        new("Error 500 when uploading a PDF", "Uploading a 2 MB PDF shows 'Something went wrong'.", "Technical issue", TicketPriority.Medium),
        new("Mobile app crashes on startup", "After the last update the Android app closes immediately.", "Technical issue", TicketPriority.Urgent),
        new("How do I add a new team member?", "I want to give my colleague access to our account.", "Other", TicketPriority.Low),
        new("Request a refund for unused seats", "We reduced our team from 10 to 6 people. Can we get a refund?", "Billing", TicketPriority.Medium),
        new("Emails go to spam", "Notification emails from your system land in our spam folder.", "Technical issue", TicketPriority.Medium),
        new("Change the account owner", "The previous owner left the company. Please move ownership to me.", "Account & login", TicketPriority.Medium),
        new("Search does not find old records", "Searching for records older than 2024 returns no results.", "Technical issue", TicketPriority.Low),
        new("API returns 429 Too Many Requests", "Our integration hits the rate limit after a few requests.", "Technical issue", TicketPriority.High),
        new("Update VAT number on invoices", "Please add our new VAT number to future invoices.", "Billing", TicketPriority.Low),
        new("Feature request: dark mode", "It would be great to have a dark theme for late shifts.", "Other", TicketPriority.Low)
    ];

    public static readonly string[] AgentReplies =
    [
        "Thanks for reporting this. I'm looking into it now.",
        "Could you send a screenshot of the error, please?",
        "We found the cause and deployed a fix. Can you try again?",
        "I've updated your account. It should work now."
    ];

    public static readonly string[] CustomerReplies =
    [
        "Thank you, it works now!",
        "Here is the screenshot you asked for.",
        "It still happens on my side, unfortunately."
    ];
}

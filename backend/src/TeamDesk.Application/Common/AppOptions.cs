namespace TeamDesk.Application.Common;

public class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Used to build links in emails, e.g. http://localhost:3000/tickets/{id}.</summary>
    public string FrontendUrl { get; set; } = "http://localhost:3000";
}

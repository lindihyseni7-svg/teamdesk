namespace TeamDesk.Entities;


public enum ActivityAction
{
    Created = 1,
    Updated = 2,
    StatusChanged = 3,
    PriorityChanged = 4,
    Assigned = 5,
    Unassigned = 6,
    Commented = 7,
    AttachmentAdded = 8,
    Escalated = 9
}


public enum EmailStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}


public enum NotificationType
{
    TicketAssigned = 1,
    StatusChanged = 2,
    NewComment = 3,
    TicketEscalated = 4
}


public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Urgent = 4
}


public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}


public enum UserRole
{
    Customer = 1,
    Agent = 2,
    Manager = 3,
    Admin = 4
}

using SupportTicket.Domain.Enums;
using SupportTicket.Domain.Exceptions;
using SupportTicket.Domain.Extensions;

namespace SupportTicket.Domain.Entities;

public class Ticket
{
    private readonly List<Message> messages = [];

    public string Id { get; private set; } = null!;

    public string Subject { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public TicketStatus Status { get; private set; }

    public TicketPriority? Priority { get; private set; }

    public int CategoryId { get; private set; }

    public string OwnerId { get; private set; } = null!;

    public string? AgentId { get; private set; }

    public IReadOnlyList<Message> Messages => messages;

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? ResolvedAt { get; private set; }

    public DateTime? ClosedAt { get; private set; }

    private Ticket() { }

    public Ticket(string subject, string description, int categoryId, string ownerId)
    {
        SetSubject(subject);
        SetDescription(description);

        Id = Guid.NewGuid().ToString();
        CategoryId = categoryId;
        OwnerId = ownerId;
        Status = TicketStatus.Open;
        CreatedAt = UpdatedAt = DateTime.Now;
    }

    public bool Update(string? subject, string? description, int? categoryId)
    {
        if (Status != TicketStatus.Open)
        {
            throw new UpdatingUnopenTicketException();
        }
        bool updated = false;
        UpdatingMiddleware(() =>
        {
            if (subject is not null)
            {
                SetSubject(subject);
                updated = true;
            }
            if (description is not null)
            {
                SetDescription(description);
                updated = true;
            }
            if (categoryId.HasValue)
            {
                CategoryId = categoryId.Value;
                updated = true;
            }
            return updated;
        });
        return updated;
    }

    public void ChangePriority(TicketPriority priority)
    {
        if (Priority == null || Status == TicketStatus.Open || Status == TicketStatus.Closed)
        {
            throw new InvalidPriorityChangeException();
        }
        UpdatingMiddleware(() => Priority = priority);
    }

    private void SetSubject(string subject)
    {
        subject.ThrowIfEmptyOrWhiteSpace("subject");
        Subject = subject;
    }

    private void SetDescription(string description)
    {
        description.ThrowIfEmptyOrWhiteSpace("description");
        Description = description;
    }

    private void UpdatingMiddleware(Action action)
    {
        action();
        UpdatedAt = DateTime.Now;
    }

    private void UpdatingMiddleware(Func<bool> func)
    {
        bool ok = func();
        if (ok)
        {
            UpdatedAt = DateTime.Now;
        }
    }

    private string ReturnAgentIdIfNotNullOrThrow()
    {
        ArgumentNullException.ThrowIfNull(AgentId, nameof(AgentId));
        return AgentId;
    }

    private static void ThrowIfStatusIsNotAssignedOrTaken(TicketStatus status)
    {
        if (status != TicketStatus.Assigned && status != TicketStatus.Taken)
        {
            throw new InvalidStatusException("Status must be assigned or taken.");
        }
    }

    private void SetSupportAgent(string agentId, TicketPriority priority, TicketStatus status)
    {
        ThrowIfStatusIsNotAssignedOrTaken(status);
        if (Status != TicketStatus.Open)
        {
            throw new InvalidStatusException(Status);
        }
        UpdatingMiddleware(() =>
        {
            AgentId = agentId;
            Priority = priority;
            Status = status;
        });
    }

    public void Unassign()
    {
        UpdatingMiddleware(() =>
        {
            ThrowIfStatusIsNotAssignedOrTaken(Status);
            AgentId = null;
            Priority = null;
            Status = TicketStatus.Open;
        });
    }

    public void Assign(string agentId, TicketPriority priority)
    {
        SetSupportAgent(agentId, priority, TicketStatus.Assigned);
    }

    public void Take(string agentId, TicketPriority priority)
    {
        SetSupportAgent(agentId, priority, TicketStatus.Taken);
    }

    public void WorkOn()
    {
        UpdatingMiddleware(() =>
        {
            ThrowIfStatusIsNotAssignedOrTaken(Status);
            Status = TicketStatus.InProgress;
        });
    }

    public void AddCommentFromCustomer(string text)
    {
        if (Status == TicketStatus.Closed)
        {
            throw new ClosedTicketException("As a customer, you cannot add comments to a closed ticket.");
        }
        UpdatingMiddleware(() =>
        {
            messages.Add(new(text, OwnerId, Id, MessageType.Comment));
            if (Status == TicketStatus.WaitingForCustomer)
            {
                Status = TicketStatus.InProgress;
            }
        });
    }

    public void AddCommentFromSupportAgent(string text)
    {
        UpdatingMiddleware(() =>
        {
            string agentId = ReturnAgentIdIfNotNullOrThrow();
            messages.Add(new(text, agentId, Id, MessageType.Comment));
            if (Status == TicketStatus.InProgress)
            {
                Status = TicketStatus.WaitingForCustomer;
            }
        });
    }

    public void AddInternalNote(string text)
    {
        UpdatingMiddleware(() =>
        {
            string agentId = ReturnAgentIdIfNotNullOrThrow();
            messages.Add(new(text, agentId, Id, MessageType.InternalNote));
        });
    }

    public void Resolve(string resolutionMessage)
    {
        if (Status != TicketStatus.InProgress)
        {
            throw new InvalidStatusException("Ticket must be in progress to resolve it.");
        }
        UpdatingMiddleware(() =>
        {
            string agentId = ReturnAgentIdIfNotNullOrThrow();
            messages.Add(new(resolutionMessage, agentId, Id, MessageType.ResolutionMessage));
            ResolvedAt = DateTime.Now;
            Status = TicketStatus.Resolved;
        });
    }

    public void Close()
    {
        if (Status != TicketStatus.Resolved)
        {
            throw new InvalidStatusException("Ticket must be resolved to close it.");
        }
        UpdatingMiddleware(() =>
        {
            Status = TicketStatus.Closed;
            ClosedAt = DateTime.Now;
            AgentId = null;
            Priority = null;
        });
    }

    public void Reopen(string reason)
    {
        if (Status != TicketStatus.Resolved)
        {
            throw new InvalidStatusException("Ticket must be resolve so you can reopen it again.");
        }
        UpdatingMiddleware(() =>
        {
            Status = TicketStatus.InProgress;
            messages.Add(new(reason, OwnerId, Id, MessageType.ReopenReason));
        });
    }
}

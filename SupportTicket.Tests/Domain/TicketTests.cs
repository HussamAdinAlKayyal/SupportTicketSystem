using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;
using SupportTicket.Domain.Exceptions;

namespace SupportTicket.Tests.Domain;

public class TicketTests
{
    [Fact]
    public void Constructor_ValidValues_InitializesTicketInOpenState()
    {
        DateTime beforeCreation = DateTime.Now;

        Ticket ticket = CreateTicket();

        DateTime afterCreation = DateTime.Now;
        Assert.False(string.IsNullOrWhiteSpace(ticket.Id));
        Assert.Equal("Payment issue", ticket.Subject);
        Assert.Equal("I need help with a payment.", ticket.Description);
        Assert.Equal(4, ticket.CategoryId);
        Assert.Equal("customer-1", ticket.OwnerId);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Null(ticket.Priority);
        Assert.Null(ticket.AgentId);
        Assert.Empty(ticket.Messages);
        Assert.Null(ticket.ResolvedAt);
        Assert.Null(ticket.ClosedAt);
        Assert.InRange(ticket.CreatedAt, beforeCreation, afterCreation);
        Assert.Equal(ticket.CreatedAt, ticket.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Constructor_EmptyOrWhitespaceSubject_ThrowsDomainException(string subject)
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() =>
            new Ticket(subject, "Description", 1, "customer-1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Constructor_EmptyOrWhitespaceDescription_ThrowsDomainException(string description)
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() =>
            new Ticket("Subject", description, 1, "customer-1"));
    }

    [Fact]
    public void Update_ValidFields_UpdatesSuppliedFieldsAndTimestamp()
    {
        Ticket ticket = CreateTicket();
        DateTime beforeUpdate = DateTime.Now;

        bool updated = ticket.Update("Updated subject", "Updated description", 9);

        Assert.True(updated);
        Assert.Equal("Updated subject", ticket.Subject);
        Assert.Equal("Updated description", ticket.Description);
        Assert.Equal(9, ticket.CategoryId);
        Assert.InRange(ticket.UpdatedAt, beforeUpdate, DateTime.Now);
    }

    [Fact]
    public void Update_SomeFieldsProvided_UpdatesOnlyNonNullFields()
    {
        Ticket ticket = CreateTicket();

        bool updated = ticket.Update("Updated subject", null, null);

        Assert.True(updated);
        Assert.Equal("Updated subject", ticket.Subject);
        Assert.Equal("I need help with a payment.", ticket.Description);
        Assert.Equal(4, ticket.CategoryId);
    }

    [Fact]
    public void Update_NoFieldsProvided_ReturnsFalseAndPreservesTimestamp()
    {
        Ticket ticket = CreateTicket();
        DateTime originalUpdatedAt = ticket.UpdatedAt;

        bool updated = ticket.Update(null, null, null);

        Assert.False(updated);
        Assert.Equal(originalUpdatedAt, ticket.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Update_EmptyOrWhitespaceSubject_ThrowsDomainException(string subject)
    {
        Ticket ticket = CreateTicket();
        DateTime originalUpdatedAt = ticket.UpdatedAt;

        Assert.Throws<EmptyOrWhiteSpaceException>(() => ticket.Update(subject, null, null));

        Assert.Equal("Payment issue", ticket.Subject);
        Assert.Equal(originalUpdatedAt, ticket.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Update_EmptyOrWhitespaceDescription_ThrowsDomainException(string description)
    {
        Ticket ticket = CreateTicket();
        DateTime originalUpdatedAt = ticket.UpdatedAt;

        Assert.Throws<EmptyOrWhiteSpaceException>(() => ticket.Update(null, description, null));

        Assert.Equal("I need help with a payment.", ticket.Description);
        Assert.Equal(originalUpdatedAt, ticket.UpdatedAt);
    }

    [Fact]
    public void Update_NonOpenStatus_ThrowsUpdatingUnopenTicketException()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);

        Assert.Throws<UpdatingUnopenTicketException>(() => ticket.Update("Updated", null, null));
    }

    [Fact]
    public void Assign_OpenStatus_SetsAgentPriorityAndAssignedStatus()
    {
        Ticket ticket = CreateTicket();
        DateTime beforeAssignment = DateTime.Now;

        ticket.Assign("agent-1", TicketPriority.High);

        Assert.Equal("agent-1", ticket.AgentId);
        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal(TicketStatus.Assigned, ticket.Status);
        Assert.InRange(ticket.UpdatedAt, beforeAssignment, DateTime.Now);
    }

    [Fact]
    public void Take_OpenStatus_SetsAgentPriorityAndTakenStatus()
    {
        Ticket ticket = CreateTicket();

        ticket.Take("agent-1", TicketPriority.Low);

        Assert.Equal("agent-1", ticket.AgentId);
        Assert.Equal(TicketPriority.Low, ticket.Priority);
        Assert.Equal(TicketStatus.Taken, ticket.Status);
    }

    [Fact]
    public void Assign_NonOpenStatus_ThrowsInvalidStatusException()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Low);

        Assert.Throws<InvalidStatusException>(() => ticket.Assign("agent-2", TicketPriority.High));
    }

    [Theory]
    [InlineData(false, TicketStatus.Assigned)]
    [InlineData(true, TicketStatus.Taken)]
    public void Unassign_AssignedOrTakenStatus_ClearsAgentAndPriorityAndReopensTicket(bool take, TicketStatus expectedInitialStatus)
    {
        Ticket ticket = CreateTicket();
        if (take)
        {
            ticket.Take("agent-1", TicketPriority.High);
        }
        else
        {
            ticket.Assign("agent-1", TicketPriority.High);
        }
        Assert.Equal(expectedInitialStatus, ticket.Status);

        ticket.Unassign();

        Assert.Null(ticket.AgentId);
        Assert.Null(ticket.Priority);
        Assert.Equal(TicketStatus.Open, ticket.Status);
    }

    [Fact]
    public void Unassign_OpenStatus_ThrowsInvalidStatusException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<InvalidStatusException>(() => ticket.Unassign());
    }

    [Theory]
    [InlineData(false, TicketStatus.Assigned)]
    [InlineData(true, TicketStatus.Taken)]
    public void WorkOn_AssignedOrTakenStatus_MovesTicketToInProgress(bool take, TicketStatus expectedInitialStatus)
    {
        Ticket ticket = CreateTicket();
        if (take)
        {
            ticket.Take("agent-1", TicketPriority.Medium);
        }
        else
        {
            ticket.Assign("agent-1", TicketPriority.Medium);
        }
        Assert.Equal(expectedInitialStatus, ticket.Status);

        ticket.WorkOn();

        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void WorkOn_OpenStatus_ThrowsInvalidStatusException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<InvalidStatusException>(() => ticket.WorkOn());
    }

    [Fact]
    public void ChangePriority_AssignedStatus_UpdatesPriority()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Low);

        ticket.ChangePriority(TicketPriority.Critical);

        Assert.Equal(TicketPriority.Critical, ticket.Priority);
    }

    [Fact]
    public void ChangePriority_OpenStatus_ThrowsInvalidPriorityChangeException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<InvalidPriorityChangeException>(() => ticket.ChangePriority(TicketPriority.High));
    }

    [Fact]
    public void ChangePriority_ClosedStatus_ThrowsInvalidPriorityChangeException()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Low);
        ticket.Close();

        Assert.Throws<InvalidPriorityChangeException>(() => ticket.ChangePriority(TicketPriority.High));
    }

    [Fact]
    public void AddCommentFromCustomer_OpenStatus_AddsCommentAsOwner()
    {
        Ticket ticket = CreateTicket();

        ticket.AddCommentFromCustomer("Any update?");

        Message message = Assert.Single(ticket.Messages);
        Assert.Equal("Any update?", message.Text);
        Assert.Equal("customer-1", message.UserId);
        Assert.Equal(ticket.Id, message.TicketId);
        Assert.Equal(MessageType.Comment, message.Type);
        Assert.Equal(TicketStatus.Open, ticket.Status);
    }

    [Fact]
    public void AddCommentFromCustomer_ClosedStatus_ThrowsClosedTicketException()
    {
        Ticket ticket = CreateTicket();
        ticket.Close();

        Assert.Throws<ClosedTicketException>(() => ticket.AddCommentFromCustomer("Any update?"));
        Assert.Empty(ticket.Messages);
    }

    [Fact]
    public void AddCommentFromCustomer_WaitingForCustomerStatus_MovesTicketToInProgress()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);
        ticket.WorkOn();
        ticket.AddCommentFromSupportAgent("Please provide more information.");
        Assert.Equal(TicketStatus.WaitingForCustomer, ticket.Status);

        ticket.AddCommentFromCustomer("Here are the details.");

        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal(2, ticket.Messages.Count);
        Assert.Equal("customer-1", ticket.Messages[1].UserId);
    }

    [Fact]
    public void AddCommentFromSupportAgent_InProgressStatus_AddsCommentAndWaitsForCustomer()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);
        ticket.WorkOn();

        ticket.AddCommentFromSupportAgent("I am investigating.");

        Message message = Assert.Single(ticket.Messages);
        Assert.Equal("agent-1", message.UserId);
        Assert.Equal(MessageType.Comment, message.Type);
        Assert.Equal(TicketStatus.WaitingForCustomer, ticket.Status);
    }

    [Fact]
    public void AddCommentFromSupportAgent_NoAssignedAgent_ThrowsArgumentNullException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<ArgumentNullException>(() => ticket.AddCommentFromSupportAgent("A comment"));
        Assert.Empty(ticket.Messages);
    }

    [Fact]
    public void AddInternalNote_AssignedAgent_AddsPrivateNote()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.High);

        ticket.AddInternalNote("Internal context.");

        Message message = Assert.Single(ticket.Messages);
        Assert.Equal("agent-1", message.UserId);
        Assert.Equal(MessageType.InternalNote, message.Type);
        Assert.Equal(TicketStatus.Assigned, ticket.Status);
    }

    [Fact]
    public void AddInternalNote_NoAssignedAgent_ThrowsArgumentNullException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<ArgumentNullException>(() => ticket.AddInternalNote("Internal context."));
        Assert.Empty(ticket.Messages);
    }

    [Fact]
    public void Resolve_AssignedAgent_AddsResolutionMessageAndSetsResolvedTimestamp()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.High);
        DateTime beforeResolve = DateTime.Now;

        ticket.Resolve("The issue is resolved.");

        Message message = Assert.Single(ticket.Messages);
        Assert.Equal("agent-1", message.UserId);
        Assert.Equal(MessageType.ResolutionMessage, message.Type);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.InRange(ticket.ResolvedAt!.Value, beforeResolve, DateTime.Now);
    }

    [Fact]
    public void Resolve_NoAssignedAgent_ThrowsArgumentNullException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<ArgumentNullException>(() => ticket.Resolve("Resolved."));
        Assert.Empty(ticket.Messages);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void Close_AssignedTicket_SetsClosedStateAndClearsAgentAssignment()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.High);
        DateTime beforeClose = DateTime.Now;

        ticket.Close();

        Assert.Equal(TicketStatus.Closed, ticket.Status);
        Assert.Null(ticket.AgentId);
        Assert.Null(ticket.Priority);
        Assert.InRange(ticket.ClosedAt!.Value, beforeClose, DateTime.Now);
    }

    [Fact]
    public void Reopen_InProgressStatus_AddsReasonAndKeepsTicketInProgress()
    {
        Ticket ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);
        ticket.WorkOn();

        ticket.Reopen("The issue has returned.");

        Message message = Assert.Single(ticket.Messages);
        Assert.Equal("customer-1", message.UserId);
        Assert.Equal(MessageType.ReopenReason, message.Type);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void Reopen_NonInProgressStatus_ThrowsInvalidStatusException()
    {
        Ticket ticket = CreateTicket();

        Assert.Throws<InvalidStatusException>(() => ticket.Reopen("Please reopen."));
        Assert.Empty(ticket.Messages);
    }

    private static Ticket CreateTicket()
    {
        return new Ticket("Payment issue", "I need help with a payment.", 4, "customer-1");
    }
}

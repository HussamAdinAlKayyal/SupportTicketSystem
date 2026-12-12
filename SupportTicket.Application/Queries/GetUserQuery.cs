using System.ComponentModel.DataAnnotations;

namespace SupportTicket.Application.Queries;

public record GetUserQuery(
    string? UserId,
    string? Username);

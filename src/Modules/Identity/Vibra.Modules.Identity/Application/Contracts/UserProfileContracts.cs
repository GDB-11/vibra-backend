namespace Vibra.Modules.Identity.Application.Contracts;

/// <summary>Datos de la cuenta del usuario. <c>Id</c> es su código público.</summary>
public sealed record UserProfileResponse(Guid Id, string Email, string DisplayName);

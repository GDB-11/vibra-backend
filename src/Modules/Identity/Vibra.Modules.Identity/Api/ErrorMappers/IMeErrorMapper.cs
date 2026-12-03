using Vibra.Modules.Identity.Api.Controllers;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Identity.Api.ErrorMappers;

/// <summary>Mapeador de errores de <see cref="MeController"/>.</summary>
public interface IMeErrorMapper : IErrorHttpMapper<IdentityModuleError>;

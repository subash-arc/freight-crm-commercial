using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Models.Dtos;

/// <summary>The permission table: roles across, functions down. A missing combination means nothing is allowed.</summary>
public sealed record PermissionTable(IReadOnlyList<Role> Roles, IReadOnlyList<AppFunction> Functions, IReadOnlyList<RolePermission> Permissions);

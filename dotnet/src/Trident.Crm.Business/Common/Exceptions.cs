namespace Trident.Crm.Business.Common;

/// <summary>A business rule refused the request (HTTP 422).</summary>
public class BusinessRuleException(string message) : Exception(message);

/// <summary>The user may not do this (HTTP 403).</summary>
public class ForbiddenException(string message) : Exception(message);

/// <summary>The requested record does not exist (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

namespace TeamDesk.Common;

/// <summary>Base type for expected errors that map to a specific HTTP status code.</summary>
public abstract class AppException(string message) : Exception(message);

public class BadRequestException(string message) : AppException(message);

public class NotFoundException(string message) : AppException(message);

public class ConflictException(string message) : AppException(message);

public class UnauthorizedException(string message) : AppException(message);

public class ForbiddenException(string message) : AppException(message);

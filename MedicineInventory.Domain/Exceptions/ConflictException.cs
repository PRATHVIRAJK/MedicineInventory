using System.Net;

namespace MedicineInventory.Domain.Exceptions;

public sealed class ConflictException(string message)
    : AppException(message, HttpStatusCode.Conflict);

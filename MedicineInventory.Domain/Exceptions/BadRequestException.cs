using System.Net;

namespace MedicineInventory.Domain.Exceptions;

public sealed class BadRequestException(string message)
    : AppException(message, HttpStatusCode.BadRequest);

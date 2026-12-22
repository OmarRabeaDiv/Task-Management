using System;

namespace TaskManagement.Application.Exceptions;

public class ConflictException(string message) : Exception(message);
